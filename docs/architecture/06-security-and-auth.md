# 06 — Security and Auth

> **Stub.** Full content lands in commit 2.

## What this will contain

The JWT issuance flow: `POST /api/auth/login` →
`AuthTokenIssuer.AuthenticateAsync` → `UserManager.CheckPasswordAsync`
→ `IJwtService.IssueAccessToken` (clock-injected lifetime
validation, because `JwtSecurityTokenHandler.ValidateToken`
uses `DateTime.UtcNow` internally and can't be
clock-injected — the workaround is documented in
[`08-decisions.md`](./08-decisions.md)) → `LoginResultDto`
with access + refresh + roles. Refresh-token rotation
explained: every refresh issues a new pair and invalidates
the old refresh token, so a leaked token can only be used
once.

The claim → role mapping: ASP.NET Core Identity stores
roles as strings; the JWT-bearer middleware reads them as
strings from `ClaimTypes.Role`; `IUserContext.Roles` parses
them back into the `UserRole` enum at the application
boundary. The enum stays internal to the process; the
wire format is strings (`"Admin"`, `"Manager"`, etc.),
which is also why `JsonStringEnumConverter` is registered
globally.

The policies table: every controller declares its policy
explicitly. The four policies in use today:

| Policy | Roles | Where |
|---|---|---|
| `Authenticated` | Admin / Manager / Employee / Auditor | reads on every controller |
| `AdminOnly` | Admin | POST/PUT on assets, vendors, maintenance |
| `ManagerOrAbove` | Admin / Manager | assign / return asset, file issue → resolve |
| `AdminOrAuditor` | Admin / Auditor | reports (read across the org) |

The hard requirement on `IUserContext.RequireUserId()`:
after `[Authorize]` runs, the principal is guaranteed
authenticated; if `RequireUserId()` ever runs without one,
that's a wiring bug, not a feature. It throws
`UnauthorizedAccessException`, which the global
`ExceptionMiddleware` maps to 403. No soft fallback.
