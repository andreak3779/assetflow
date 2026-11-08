# 03 — Request Lifecycle

> One HTTP request, end to end. Everything here is real — the
> class names, the exception types and the status codes are the
> ones in the code, not illustrations.

## The example

We'll follow the request that files an issue against an asset:

```http
POST /api/issues
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "assetId": "6f1c9e2a-...-b3d4",
  "title": "Laptop screen flickers",
  "description": "Display flickers when the lid angle changes.",
  "priority": "High"
}
```

Response:

```http
201 Created
Content-Type: application/json

"9b2e4f10-...-7c21"
```

## The full path

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser<br/>(Angular)
    participant MW as ExceptionMiddleware
    participant C as CORS
    participant A as Authentication
    participant Z as Authorization
    participant Ct as IssuesController
    participant S as MediatR Sender
    participant V as ValidationPipelineBehavior
    participant H as CreateAssetIssueHandler
    participant U as IUnitOfWork
    participant E as EmployeeRepository
    participant Db as AssetFlowDbContext
    participant Au as AuditLog<br/>(SaveChanges override)
    participant Cb as Cosmos

    B->>MW: POST /api/issues + Bearer token
    MW->>C: next()
    C->>A: next()
    A->>Z: principal populated
    Z->>Ct: [Authorize] passes
    Ct->>S: Send(CreateAssetIssueCommand)
    S->>V: dispatch
    V->>V: FluentValidation.ValidateAsync
    alt invalid
        V-->>Ct: ValidationException
        Ct-->>MW: throws
        MW-->>B: 400 problem+json
    end
    Ct->>H: Handle(command, ct)
    H->>U: Assets.GetByIdAsync(assetId)
    U->>Db: query
    Db->>Cb: SELECT
    H->>U: Employees.GetByUserIdAsync(userId)
    U->>E: cross-store lookup
    E->>Cb: ApplicationUser.EmployeeId → Employee.Id
    H->>H: AssetIssue.Create(...) — domain factory
    H->>U: AssetIssues.AddAsync(issue)
    H->>U: SaveChangesAsync()
    U->>Db: SaveChangesAsync()
    Db->>Au: ApplyAudit() — change tracker scan
    Au->>Db: AuditLogs.Add(row)
    Db->>Cb: INSERT issue + audit row
    H-->>Ct: issue.Id
    Ct-->>B: 201 Created + id
```

## Step by step

### 1. The browser attaches the token

`jwtInterceptor` adds `Authorization: Bearer <token>` from
`AuthService.accessToken()`. If the token has expired, the
interceptor catches the 401, calls `/api/auth/refresh` **once**
(shared across concurrent requests via `shareReplay`), and retries
the original request with the new token. If the refresh fails, it
logs out and re-throws.

Anonymous requests — `POST /api/auth/login` — pass through with no
header.

### 2. ExceptionMiddleware goes first

```mermaid
graph LR
    A["HTTP in"] --> B["ExceptionMiddleware"]
    B --> C["UseCors"]
    C --> D["UseAuthentication"]
    D --> E["UseAuthorization"]
    E --> F["Controller"]
```

`ExceptionMiddleware` sits outermost so that *every* downstream
exception becomes a well-shaped `application/problem+json`
response instead of a generic 500 page. Its mapping table:

| Exception | Status | Title |
|---|---|---|
| `ValidationException` | **400** | Validation failed (with per-field errors) |
| `ArgumentException` | **400** | Invalid argument |
| `KeyNotFoundException` | **404** | Resource not found |
| `DuplicateAssetTagException` | **409** | Duplicate asset tag |
| `DomainException` (base) | **409** | Domain rule violation |
| `UnauthorizedAccessException` | **403** | Forbidden |
| `AuthenticationException` | **401** | Unauthorized |
| `InvalidJwtException` | **401** | Invalid token |
| anything else | **500** | Server error (generic message) |

`DomainException` is the base of the six named domain exceptions,
so one `catch` clause covers every state-machine violation. It maps
to **409 Conflict** — RFC 9110 reserves 422 for syntactically valid
but semantically incorrect *request content*, and a state-machine
violation ("can't assign a retired asset") is 409 (see decision #4
in [`08-decisions.md`](./08-decisions.md)).

### 3. CORS runs before authentication

A browser preflight (`OPTIONS`) deliberately carries no credentials.
If authorization ran first, the `[Authorize]` filter would reject
the preflight with 401 and the real request would never be sent.
`Program.cs` puts `UseCors` ahead of `UseAuthentication`.

The allowed origins come from `Cors:AllowedOrigins` in
configuration — by default `http://localhost:4200`, the Angular dev
server.

### 4. Authentication populates the principal

`AddJwtAuthentication` configures the bearer middleware with:

| Setting | Value |
|---|---|
| `ValidateIssuer` | `Jwt:Issuer` (`assetflow-dev`) |
| `ValidateAudience` | `Jwt:Audience` (`assetflow-ui`) |
| `ValidateLifetime` | true |
| `ValidateIssuerSigningKey` | true (HS256, `Jwt:SigningKey`) |
| `ClockSkew` | 1 minute |
| `NameClaimType` | `ClaimTypes.NameIdentifier` |
| `RoleClaimType` | `ClaimTypes.Role` |

On success, `HttpContext.User` holds the principal. From this point
`IUserContext` can read the user id and roles.

### 5. Authorization checks the policy

`IssuesController` carries `[Authorize(Policy = AuthorizationPolicies.Authenticated)]`
— any signed-in user may file an issue. The four policies are
registered in `IdentityServiceExtensions`:

| Policy | Roles |
|---|---|
| `AssetFlow.AdminOnly` | Admin |
| `AssetFlow.ManagerOrAbove` | Admin, Manager |
| `AssetFlow.AdminOrAuditor` | Admin, Auditor |
| `AssetFlow.Authenticated` | any authenticated user |

A failed policy check returns **401** (unauthenticated) or **403**
(wrong role) — the framework's behaviour, before the handler runs.

### 6. The controller dispatches

`IssuesController.Create` is a thin HTTP shell:

```csharp
var command = new CreateAssetIssueCommand(dto);
var id = await _sender.Send(command, ct);
return CreatedAtAction(nameof(GetById), new { id }, id);
```

It does no business logic and touches no repository. It binds the
body, dispatches, and shapes the response. The controllers' only
real responsibilities are: model binding, policy attributes, and
mapping the result to an HTTP shape.

### 7. Validation runs before the handler

`ValidationPipelineBehavior` is registered as a MediatR pipeline
behaviour, so it intercepts every `Send`:

```mermaid
graph LR
    S["Send(command)"] --> B["ValidationPipelineBehavior"]
    B -->|"validators for this request type"| V["FluentValidation"]
    V -->|"failures"| E["ValidationException → 400"]
    V -->|"ok"| H["Handler.Handle()"]
```

`CreateAssetIssueValidator` checks `AssetId` isn't `Guid.Empty`,
`Title` is present and ≤ 200 chars, `Priority` is a defined enum
value, and `Description` is 5–2000 chars.

Notably there is **no** rule for the reporter — it isn't a
client-supplied value (see step 9).

If there are no validators registered for a request type, the
behaviour passes straight through.

### 8. The handler does the work

`CreateAssetIssueHandler` orchestrates three things:

1. **Confirm the asset exists** — `Assets.GetByIdAsync` → 404 if
   missing.
2. **Resolve the caller** — `Employees.GetByUserIdAsync(userId)`.
3. **Create the entity** — via the domain factory, which enforces
   its own invariants.

### 9. The reporter is derived server-side

This is the part worth reading twice. The issue's reporter is
**not** taken from the request body. The handler resolves it from
the authenticated caller's linked `Employee` row:

```mermaid
graph LR
    A["JWT NameIdentifier"] --> B["_userContext.RequireUserId()"]
    B --> C["UserManager.FindByIdAsync"]
    C --> D["ApplicationUser.EmployeeId"]
    D --> E["Employee.Id (Cosmos)"]
    E --> F["AssetIssue.ReportedByEmployeeId"]
```

The bridge crosses the two stores: `ApplicationUser` lives on the
Identity SQLite database, `Employee` lives on Cosmos. The
`EmployeeRepository` is the only place that knows this.

If the authenticated account has no linked `Employee` row, the
handler throws `UnauthorizedAccessException` → **403**. The caller
is authenticated, but the request can't be attributed to anyone —
that's an authorization failure, not a missing resource.

This matters because an earlier version accepted
`ReportedByEmployeeId` on the wire, which let any authenticated
user file an issue impersonating another employee.

### 10. The domain enforces the rules

`AssetIssue.Create` is a static factory. It validates that the
asset id and reporter id are non-empty, that the title is present,
and that the priority is a defined enum value — throwing
`ArgumentException` (→ 400) for bad input. The issue starts in
`Open` status.

The domain owns the state machine. A handler never sets
`issue.Status = ...` directly; it calls a transition method that
checks the current state first.

### 11. The unit of work saves, and the audit trail fires

`IUnitOfWork.SaveChangesAsync()` delegates to
`AssetFlowDbContext.SaveChangesAsync()`, which is overridden:

```mermaid
graph LR
    A["SaveChangesAsync()"] --> B["ApplyAudit()"]
    B --> C["scan ChangeTracker"]
    C --> D["Added / Modified / Removed<br/>on the 8 auditable entity types"]
    D --> E["build AuditLog row<br/>entity name + id + diff + user id"]
    E --> F["AuditLogs.Add(row)"]
    F --> G["base.SaveChangesAsync()"]
    G --> H["issue + audit row<br/>written together"]
```

The audit row is added to the same context, so it lands in the
same write as the change it records. `AuditLog` itself is excluded
from auditing — otherwise the audit trail would audit itself,
recursively.

The user id on the audit row comes from `IUserContext` — null for
background jobs and seeds.

### 12. The response goes back

The handler returns `issue.Id`; the controller wraps it in
`201 Created` with a `Location` header. The middleware sees no
exception, so it passes the response through untouched.

## Error paths

```mermaid
graph TD
    A["Request"] --> B{"Handler throws?"}
    B -->|no| C["200 / 201"]
    B -->|yes| D{"Exception type"}
    D -->|ValidationException| E["400 + field errors"]
    D -->|ArgumentException| F["400"]
    D -->|KeyNotFoundException| G["404"]
    D -->|DomainException| H["409"]
    D -->|UnauthorizedAccessException| I["403"]
    D -->|AuthenticationException| J["401"]
    D -->|anything else| K["500 + logged"]
```

Every path returns `application/problem+json`:

```json
{
  "type": "https://httpstatuses.io/409",
  "title": "Domain rule violation",
  "status": 409,
  "detail": "Asset AST-00012 is not available for assignment.",
  "instance": "/api/assets/6f1c9e2a-.../assign"
}
```

## What this trace shows

- **The controller is a shell.** Two lines of logic, no branching.
- **Exactly one behaviour crosses the boundary.** Validation is the
  only thing that runs before the handler.
- **The operator identity is server-derived.** Nothing that
  matters can be forged by the client.
- **The domain owns the rules.** Handlers orchestrate; entities
  decide.
- **Every failure is a shaped response.** No stack traces reach the
  client; the 500 path logs the detail and returns a generic
  message.

## Related

- [`02-architecture-overview.md`](./02-architecture-overview.md) — the static view
- [`04-domain-model.md`](./04-domain-model.md) — the state machines
- [`05-data-architecture.md`](./05-data-architecture.md) — where the writes land
- [`06-security-and-auth.md`](./06-security-and-auth.md) — the auth steps in detail
