# 08 — Decisions

> **Stub.** Full content lands in commit 3.

## What this will contain

A condensed ADR (architectural decision record) list. Each
entry: *In <phase> we decided X over Y because Z*. The
goal is to save the next reader from re-litigating closed
debates.

The list (full rationales land in commit 3):

1. **Cosmos DB Emulator over SQL Server / Postgres** — the
   portfolio goal is to demonstrate a non-relational
   store; the emulator runs locally with no Azure
   subscription; `Microsoft.EntityFrameworkCore.Cosmos` 10
   supports the model cleanly. Trade-off: no `GroupBy` across
   partitions; workaround documented in
   [`05-data-architecture.md`](./05-data-architecture.md).

2. **Identity split (Cosmos + SQLite) over single-store
   Cosmos** — the Cosmos provider doesn't support
   `IdentityDbContext` in EF Core 10. Future option A: a
   custom `IUserStore<ApplicationUser>` over Cosmos. Tracked
   but not in scope.

3. **Hand-rolled test fakes over Moq** — the assertion is
   "this handler called `SaveChangesAsync` exactly once,"
   which is more direct with a fake. Moq would require
   `Verify()` per test, which obscures intent.

4. **RFC 9110 409 Conflict over 422 Unprocessable Entity for
   state-machine violations** — RFC 9110 reserves 422 for
   syntactically valid but semantically incorrect request
   content. A state-machine violation ("can't assign a
   retired asset") is RFC 9110's definition of 409.

5. **`JsonStringEnumConverter` globally over per-property
   opt-in** — Angular types use string-literal unions for
   enums; matching the wire format to the client type
   system avoids integer-ordinal fragility. The
   `LoginResultDto.Roles` field is now
   `IReadOnlyCollection<string>` (role names), not
   `IReadOnlyCollection<UserRole>` (enum).

6. **`RequireUserId()` throws on anonymous (hard
   requirement) over soft fallback** — if `[Authorize]`
   guarantees an authenticated principal, then a null user
   id in the handler is a wiring bug, not a feature. The
   throw surfaces it; the global middleware maps it to 403.

7. **Manual `workflow_dispatch` CI over auto-on-PR** — the
   project decision is "no production deploy." Auto-on-PR
   CI without a deploy target is half a safety net; manual
   runs before merge replace it with discipline.

8. **No production deploy** — portfolio sample, runs
   locally. Documented prominently in the root README and
   the status doc.
