# 06 — Security and Auth

> How a caller proves who they are, what that buys them, and how
> the app decides what they may see.

## The shape of it

```mermaid
graph LR
    subgraph Client["Browser"]
        LS["sessionStorage<br/>assetflow.auth"]
    end

    subgraph API["API"]
        AuthC["AuthController<br/>/api/auth/login<br/>/api/auth/refresh"]
        Bearer["JWT bearer middleware"]
        Pol["4 authorization policies"]
        UCtx["IUserContext<br/><i>CurrentUserService</i>"]
    end

    subgraph Stores["Stores"]
        Ident[("SQLite<br/>users, roles,<br/>refresh tokens")]
        Cos[("Cosmos<br/>employees")]
    end

    LS -->|"| POST /api/auth/login<br/>email + password"| AuthC
    AuthC -->|"UserManager"| Ident
    AuthC -->|"issues access + refresh"| Client
    Client -->|"Bearer access token"| Bearer
    Bearer -->|"populates HttpContext.User"| Pol
    Pol --> UCtx
    UCtx -->|"cross-store lookup"| Cos
```

There are **two tokens**, with different jobs:

| Token | Format | Lifetime | Storage | Purpose |
|---|---|---|---|---|
| **Access** | JWT, HS256 | 15 min | `sessionStorage` | proves identity on every request |
| **Refresh** | opaque random 32 bytes, base64url | 7 days | `sessionStorage` + `ApplicationUser.RefreshToken` | mints new access tokens |

## Login

```mermaid
sequenceDiagram
    participant U as User
    participant A as AuthController
    participant H as LoginCommandHandler
    participant T as AuthTokenIssuer
    participant UM as UserManager
    participant J as JwtService

    U->>A: POST /api/auth/login {email, password}
    A->>H: Send(LoginCommand)
    H->>T: AuthenticateAsync(email, password)
    T->>UM: FindByEmailAsync(email)
    UM-->>T: ApplicationUser | null
    T->>UM: CheckPasswordAsync(user, password)
    alt invalid credentials
        UM-->>T: false
        T-->>H: AuthenticationException
        H-->>A: throws
        A-->>U: 401 "Invalid email or password."
    else valid
        T->>UM: GetRolesAsync(user)
        UM-->>T: ["Admin", ...]
        T->>J: IssueAccessToken(user.Id, roles)
        J-->>T: token + expiry
        T->>T: GenerateRefreshToken()
        T->>UM: UpdateAsync(user) — persist rotated refresh token
        T-->>H: LoginResultDto
        H-->>A: result
        A-->>U: 200 {accessToken, refreshToken,<br/>accessTokenExpiresAt, userId, email, roles[]}
    end
```

Two details matter:

**The failure message is generic.** "Invalid email or password."
whether the email exists or the password was wrong. The handler
deliberately doesn't leak which side failed.

**Passwords are hashed by ASP.NET Core Identity.** The default
`PasswordHasher<TUser>` uses PBKDF2 with a per-user salt. The API
never sees a plaintext password after hashing.

### Password policy

Configured in `AddAssetFlowIdentity`:

| Rule | Value |
|---|---|
| Minimum length | 12 |
| Require digit, lower, upper, non-alphanumeric | yes |
| Unique characters | ≥ 4 |
| Unique email | yes |
| Lockout | 5 attempts, 5 minutes |
| Require confirmed account | **no** (dev only) |

The seeded users use a single shared password documented in
`SeedUsersHostedService`.

## The access token

Signed with **HS256** (HMAC-SHA256) using a symmetric key from
`Jwt:SigningKey`.

| Claim | Value |
|---|---|
| `sub` | the user id |
| `ClaimTypes.NameIdentifier` | the user id (explicit — the `NameClaimType` mapping isn't guaranteed by every handler) |
| `ClaimTypes.Role` | one claim per role, as the enum's `ToString()` |
| `jti` | a fresh GUID per token |
| `iss` | `Jwt:Issuer` (`assetflow-dev`) |
| `aud` | `Jwt:Audience` (`assetflow-ui`) |
| `nbf` / `exp` | from the injected clock |

### Validation

The bearer middleware uses these parameters:

| Setting | Value |
|---|---|
| `ValidateIssuer` | true |
| `ValidateAudience` | true |
| `ValidateLifetime` | true |
| `ValidateIssuerSigningKey` | true |
| `ClockSkew` | 1 minute |
| `NameClaimType` | `ClaimTypes.NameIdentifier` |
| `RoleClaimType` | `ClaimTypes.Role` |

The **same** `JwtService` instance issues and validates — it's
registered `Singleton` alongside `JwtSettings`, so both paths share
one key and one set of parameters by construction.

### The clock-skew subtlety

`JwtService.ValidateAccessToken` validates the **signature** using
the framework, but checks **lifetime** by hand against the injected
`IDateTimeProvider`:

```csharp
// We do the validation by hand instead of delegating to
// JwtSecurityTokenHandler.ValidateToken because the handler
// uses DateTime.UtcNow internally for lifetime checks — that
// makes it impossible to drive expiry in tests with the
// FakeDateTimeProvider.
```

Without this, a test couldn't produce an expired token without
waiting 15 minutes. The `±1 minute` skew applies to both.

### Why HS256 and not JWKS

HS256 means one shared key: whoever can validate a token can also
mint one. That's fine for a single process. A multi-instance
deployment would need asymmetric signing (RS256) with a published
JWKS so instances can validate without the private key. Out of
scope — see the `JwtService` doc comment.

## The refresh flow

```mermaid
sequenceDiagram
    participant B as Browser
    participant I as jwtInterceptor
    participant A as /api/auth/refresh
    participant T as AuthTokenIssuer
    participant U as UserManager

    B->>I: GET /api/assets (with expired access token)
    I->>A: GET /api/assets
    A-->>I: 401 Unauthorized
    I->>I: refreshOnce(auth) — shared across concurrent 401s
    I->>A: POST /api/auth/refresh {refreshToken}
    A->>T: RefreshAsync(refreshToken)
    T->>U: find user by RefreshToken
    alt not found or expired
        T-->>A: AuthenticationException → 401
        I->>I: auth.logout() → redirect to /login
    else valid
        T->>T: issue new access token
        T->>T: generate NEW refresh token
        T->>U: UpdateAsync — persist (rotates)
        T-->>A: new pair
        A-->>I: new pair
        I->>I: retry original request with new access token
    end
```

### Refresh tokens rotate

Every refresh issues a **new** refresh token and overwrites the
stored one. A refresh token is therefore single-use. If one is
replayed after rotation, it won't match anything and the request
fails with 401.

### One refresh at a time

The Angular interceptor keeps a single in-flight refresh observable
in a module-level variable, shared with `shareReplay({ bufferSize: 1,
refCount: false })`. Ten concurrent requests that all 401 produce
**one** refresh call, not ten. `finalize` clears the reference once
it settles, so the next 401 starts a fresh one.

The refresh endpoint itself is never retried on 401 — a failure
there means the session is dead, so the interceptor logs out.

## The four policies

Registered in `IdentityServiceExtensions.AddJwtAuthentication`:

| Policy | Requires | Used by |
|---|---|---|
| `AssetFlow.AdminOnly` | Admin | asset create/update, vendor write, employee create |
| `AssetFlow.ManagerOrAbove` | Admin, Manager | asset assign/return, issue status |
| `AssetFlow.AdminOrAuditor` | Admin, Auditor | all three report endpoints |
| `AssetFlow.Authenticated` | any signed-in user | asset list/detail, dashboard summary, issue create, assignments |

Policy names live in `AuthorizationPolicies`, so the string in
`[Authorize(Policy = ...)]` can't drift from the one registered in
DI.

### The endpoint matrix

| Endpoint | Policy |
|---|---|
| `POST /api/auth/login`, `POST /api/auth/refresh` | anonymous |
| `GET /api/assets`, `GET /api/assets/{id}` | Authenticated |
| `POST /api/assets`, `PUT /api/assets/{id}` | AdminOnly |
| `POST /api/assets/{id}/assign`, `/return` | ManagerOrAbove |
| `GET /api/assignments/my` | Authenticated |
| `GET /api/assignments/team/{managerId}` | Manager-of-own-team OR Admin/Auditor |
| `GET /api/assignments` | AdminOrAuditor |
| `GET /api/dashboard/summary` | Authenticated (role-scoped server-side) |
| `GET /api/reports/*` | AdminOrAuditor |
| `GET /api/issues`, `POST /api/issues` | Authenticated |
| `POST /api/issues/{id}/status` | ManagerOrAbove |
| `POST /api/maintenance`, `PUT /api/maintenance/{id}` | AdminOnly |
| `POST /api/maintenance/{id}/complete` | AdminOnly |
| `POST /api/vendors`, `PUT /api/vendors/{id}` | AdminOnly |
| `POST /api/employees` | AdminOnly |
| `GET /api/categories`, `/departments`, `/employees`, `/vendors` | Authenticated |

## `IUserContext` — the operator's identity

Handlers never read `HttpContext` directly. They ask
`IUserContext`:

```csharp
public interface IUserContext
{
    bool IsAuthenticated { get; }
    string? UserId { get; }
    IReadOnlyCollection<UserRole> Roles { get; }
    string RequireUserId();
}
```

`CurrentUserService` implements it over `HttpContextAccessor`.
`RequireUserId()` **throws** `UnauthorizedAccessException` when
there's no principal — a null user id at that point is a wiring
bug, not a feature (decision #6 in
[`08-decisions.md`](./08-decisions.md)).

### The operator is never client-supplied

This is the security invariant the codebase protects most
carefully. The operator's id comes from the JWT claim, never from
the request body:

| Handler | Operator source |
|---|---|
| `AssignAssetHandler` | `_userContext.RequireUserId()` → `AssetAssignment.AssignedByUserId` |
| `ReturnAssetHandler` | same → `AssetAssignment.ReturnedByUserId` |
| `CreateAssetIssueHandler` | derives the **reporter** from the caller's linked `Employee` row |
| `CreateMaintenanceRecordHandler` | `_userContext.RequireUserId()` → `LoggedByUserId` |
| `UpdateIssueStatusHandler` | same → `ResolvedByUserId` |

The issue case is the sharpest example: an earlier version accepted
`ReportedByEmployeeId` on the wire, which let any authenticated
user file an issue impersonating another employee. Now the
reporter is resolved server-side through the cross-store
`ApplicationUser.EmployeeId` → `Employee.Id` bridge, and a caller
with no linked employee gets **403** rather than a silent
mis-attribution.

## Role-scoped data, not just role-gated endpoints

Authorization isn't only about which endpoints you may call. The
**dashboard** is available to every authenticated user, but returns
different numbers to different roles.

```mermaid
graph TD
    A["GET /api/dashboard/summary"] --> B{"Roles"}
    B -->|"Admin or Auditor"| C["scope = all<br/>org-wide counts"]
    B -->|"Manager"| D{"Linked Employee?"}
    B -->|"Employee"| E{"Linked Employee?"}
    D -->|yes| F["scope = team<br/>self + direct reports"]
    D -->|no| G["scope = unknown<br/>all zeros"]
    E -->|yes| H["scope = self<br/>own footprint"]
    E -->|no| G
    C --> I["DashboardSummaryDto"]
    F --> I
    H --> I
    G --> I
```

The `Scope` field on the response tells the UI what it got, so the
front end can label it honestly rather than implying org-wide data.

A caller who is authenticated but has **no linked employee row**
gets `scope = "unknown"` and all zeros — not an error, and
definitely not org-wide data. That case is real: an Auditor who
isn't an employee.

### What "scoped" means precisely

| Scope | Assets counted | Issues counted | Assignments counted |
|---|---|---|---|
| `all` | every asset in the org | every active issue | every active assignment |
| `team` | assets the manager + their direct reports **currently hold** | issues they reported | their active assignments |
| `self` | assets the employee **currently holds** | issues they reported | their active assignments |

Scoped asset counts come from a per-status breakdown of the assets
the scope actively holds. A returned asset is back in the pool and
isn't attributable to anyone, so scoped views legitimately report
`AvailableAssets = 0`.

## The client side

### Where the token lives

`sessionStorage['assetflow.auth']`, holding:

```json
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "k3Jf9dQm...",
  "accessTokenExpiresAt": "2026-11-08T15:04:00.000Z",
  "userId": "6f1c9e2a-...",
  "email": "alice.anderson@assetflow.example.com",
  "roles": ["Admin"]
}
```

`sessionStorage` rather than `localStorage`: the session dies when
the tab closes. It's still readable by any script on the page, so
it's strictly better than a cookie but not immune to XSS.

### Hydration

`AuthService`'s constructor reads `sessionStorage` and, if the
stored access token hasn't expired, populates the `currentUser`
signal — **without a network call**. An expired session is never
hydrated; the refresh token is kept so a later 401 can still
recover.

### Guards

| Guard | Purpose |
|---|---|
| `authGuard` | `canActivate` — requires a signed-in user; redirects to `/login` |
| `roleGuard(roles)` | `canActivate` — requires one of the listed roles; Admin passes everything |

Both read the `currentUser` signal. `roleGuard` redirects to
`/dashboard?denied=true` when it refuses, so the shell can explain
why.

## Known limitations

Stated plainly, because a portfolio project should be honest about
its edges.

| Limitation | Impact | Mitigation in a real system |
|---|---|---|
| **Signing key committed to `appsettings.json`** | the key is in version control | Key Vault or user-secrets; the file says so |
| **HS256 single-process** | every instance can mint tokens | RS256 + JWKS |
| **No token revocation** | a stolen access token is valid for its full 15 minutes | shorter TTL, or a deny-list |
| **Refresh token in `sessionStorage`** | readable by any script on the page | httpOnly, Secure, SameSite cookie |
| **No CSRF protection** | not needed — the API is bearer-token only, not cookie-authenticated | if cookies were used, add anti-forgery tokens |
| **No rate limiting on `/api/auth/login`** | brute-forceable | ASP.NET Core rate limiting middleware |
| **No audit of auth events** | logins aren't recorded | log to the `AuditLog` or a SIEM |
| **4 skipped integration tests** | the Cosmos path is exercised indirectly, not directly | a Cosmos-enabled CI leg |

## Related

- [`02-architecture-overview.md`](./02-architecture-overview.md) — where the middleware sits
- [`03-request-lifecycle.md`](./03-request-lifecycle.md) — the auth steps in a request
- [`04-domain-model.md`](./04-domain-model.md) — `UserRole` and the domain's view of roles
- [`05-data-architecture.md`](./05-data-architecture.md) — the Identity store
- [`08-decisions.md`](./08-decisions.md) — why these choices
