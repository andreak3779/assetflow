# 03 — Request Lifecycle

> **Stub.** Full content lands in commit 3.

## What this will contain

Three end-to-end sequence diagrams covering the canonical
request shapes:

1. **Login** (`POST /api/auth/login`) — anonymous → 200 + JWT.
   Shows how the request bypasses `[Authorize]`, hits the
   handler, validates credentials via `UserManager`, and
   returns a token via `IAuthTokenIssuer`.

2. **Create asset** (`POST /api/assets` as Admin) — Bearer
   token → 201 + Location header. Shows the full pipeline:
   JWT bearer middleware → `[Authorize(Policy = AdminOnly)]` →
   controller binding → `ValidationPipelineBehavior` →
   `CreateAssetHandler` → `IUnitOfWork` → EF Core → Cosmos
   → `SaveChangesAsync` interceptor writes one `AuditLog`
   row → response.

3. **Assign asset** (`POST /api/assets/{id}/assign` as
   Manager) — Bearer token → 200 + assignment id. Shows the
   same pipeline plus the `IUserContext.RequireUserId()`
   call inside the handler, which is the P1.5 hard
   requirement: throw on anonymous, never soft-fallback.

## Key checkpoints (recap)

- `app.UseExceptionMiddleware()` is the **first** middleware
  so every other layer can throw without bypassing it.
- `app.UseAuthentication()` and `app.UseAuthorization()` are
  before the controller pipeline; the `[Authorize]` attributes
  see the populated `HttpContext.User`.
- `ValidationPipelineBehavior<,>` runs in the MediatR
  pipeline, not in MVC, so any non-controller caller (tests,
  future in-process invocations) also gets validation.
- `AssetFlowDbContext.SaveChangesAsync` is the **last** step
  before the response; the audit log lives in the same
  transaction so a successful HTTP response implies a
  successful audit write.
