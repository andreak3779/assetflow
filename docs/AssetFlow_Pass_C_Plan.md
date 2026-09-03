# AssetFlow — Pass C Plan (P3 reporting endpoints + P2.5 wiring)

> Sequenced plan for the Phase 4 close-out work. Each sub-step is one
> commit with `dotnet test` green at the end. No CI runs in between —
> `dotnet test` is the safety net. Effort estimates assume 20+ hrs/wk
> focus on a single dev (you, on this machine, against the Cosmos DB
> Emulator in Docker).

## Source-of-truth references

- `docs/AssetFlow_Project_Plan.md` — endpoint catalogue (lines 280–314) and P3/P3.x items
- `docs/AssetFlow_STATUS.md` — what's actually in `main` (P3 currently ❌, P2.5 currently 🟡)
- This document — the sequenced work plan that bridges the two

## Goals

1. Land P3.1 (`ReportsController` × 3) and P3.2 (`DashboardController`).
2. Wire up P2.5 properly — `GetTeamAssignmentsHandler` is already built but currently
   Admin-only. Loosen the authorization to "the caller themselves (their user id resolves
   to the ManagerId) OR an Admin/Auditor", per the plan's original intent.
3. Land P3.3 — push `Skip/Take` into `IAssetIssueRepository.GetIssuesPagedAsync` so
   `GetIssuesHandler` doesn't materialize the whole table on big tenants.
4. Land P3.4 — integration tests for every new controller action (403/404/409 paths).
5. Keep `dotnet test` green at every commit boundary.

## Sequencing

One commit per sub-step. Each commit:

1. Code changes (handler → repo → DTO → controller → tests)
2. `dotnet build` clean
3. `dotnet test` green
4. `AssetFlow.API.http` updated if a new endpoint was added

---

### C1 — P3.1.a `GET /api/reports/assets-by-status` (~45 min)

**Status doc items:** P3.1 (first third)
**Risk:** Low — the heavy lifting (`GetCountByStatusAsync`) already exists.

**Code changes:**

- `Application/Queries/ReportQueries.cs` (new file)
  - `record GetAssetsByStatusReportQuery() : IRequest<AssetsByStatusReportDto>`
- `Application/Handlers/GetAssetsByStatusReportHandler.cs` (new)
  - Calls `_uow.Assets.GetCountByStatusAsync(ct)` and maps every `AssetStatus`
    enum value to a row in the report DTO (zero rows for absent statuses is
    intentional — the consumer renders the bar chart; missing bars are visible).
  - No auth — the controller enforces it.
- `Application/Dtos/ReportDtos.cs` (new file)
  - `record AssetsByStatusReportDto(IReadOnlyList<AssetsByStatusRowDto> Rows)`
  - `record AssetsByStatusRowDto(string Status, int Count)`
- `Application/Abstractions/IAssetRepository.cs` — **no change** (already has the method)
- `tests/AssetFlow.Tests/Fakes/FakeAssetRepository.cs` — verify `GetCountByStatusAsync`
  returns the seed counts; if not, implement it now
- `tests/AssetFlow.Tests/Unit/Application/GetAssetsByStatusReportHandlerTests.cs` (new)
  - 4 tests: empty fleet returns all-zero rows, mixed-status seed returns
    correct totals, every `AssetStatus` enum value is present in the output
    (even with zero count), no SaveChanges called (it's a query handler)
- `API/Controllers/ReportsController.cs` (new)
  - `[ApiController]`, `[Route("api/reports")]`,
    `[Authorize(Policy = AuthorizationPolicies.AdminOrAuditor)]`
  - `GET /assets-by-status` → dispatches `GetAssetsByStatusReportQuery`,
    declares `[ProducesResponseType(typeof(AssetsByStatusReportDto), 200)]`
    + `[ProducesResponseType(StatusCodes.Status401Unauthorized)]`
    + `[ProducesResponseType(StatusCodes.Status403Forbidden)]`
- `API/AssetFlow.API.http` — add the curl example

**Verification:**
- `dotnet test` green
- Manual: `curl https://localhost:5001/api/reports/assets-by-status` with an
  Admin JWT returns 200 with a 5-row array (Available/Assigned/UnderMaintenance/Retired/Disposed)

**Risk:** Low.

---

### C2 — P3.1.b `GET /api/reports/warranty-expiring` (~45 min)

**Status doc items:** P3.1 (second third)
**Risk:** Low. `Asset.WarrantyExpiry` is already mapped (B1).

**Code changes:**

- `Application/Abstractions/IAssetRepository.cs`
  - Add `Task<IReadOnlyList<Asset>> GetWarrantyExpiringAsync(int withinDays, CancellationToken ct = default)`
- `Infrastructure/Repositories/AssetRepository.cs`
  - Implement as
    `_db.Assets.Where(a => a.WarrantyExpiry != null && a.WarrantyExpiry <= today.AddDays(withinDays) && a.WarrantyExpiry >= today && a.Status == AssetStatus.Available).OrderBy(a => a.WarrantyExpiry).ToListAsync(ct)`
    — only Available assets, only *future* expiries (a warranty that expired
    last week is already a sunk cost; report on the upcoming ones).
- `tests/AssetFlow.Tests/Fakes/FakeAssetRepository.cs`
  - Same method, in-memory scan
- `Application/Queries/ReportQueries.cs`
  - `record GetWarrantyExpiringReportQuery(int WithinDays = 30) : IRequest<WarrantyExpiringReportDto>`
- `Application/Handlers/GetWarrantyExpiringReportHandler.cs` (new)
  - Resolves `today` from `IDateTimeProvider` (testable, no `DateTime.UtcNow` in handler),
    calls `GetWarrantyExpiringAsync`, maps to DTO with the days-until-expiry derived in
    the handler (DTO carries `DaysUntilExpiry : int` so the UI doesn't need to re-derive).
  - Validator: `WithinDays` must be 1..365.
- `Application/Dtos/ReportDtos.cs`
  - `record WarrantyExpiringReportDto(IReadOnlyList<WarrantyExpiringRowDto> Rows)`
  - `record WarrantyExpiringRowDto(Guid AssetId, string AssetTag, string AssetName, DateOnly WarrantyExpiry, int DaysUntilExpiry)`
- `Application/Validators/GetWarrantyExpiringReportValidator.cs` (new)
- `tests/AssetFlow.Tests/Unit/Application/GetWarrantyExpiringReportHandlerTests.cs` (new)
  - 5 tests: only Available+future-expiring assets returned, ordered by
    expiry ascending, derived `DaysUntilExpiry` correct, empty result
    returns empty list (not null), Anonymous rejected by validator
- `API/Controllers/ReportsController.cs`
  - `GET /warranty-expiring?withinDays=30` (default 30)
- `API/AssetFlow.API.http` — add the curl example

**Verification:**
- `dotnet test` green
- Manual: seed an asset with `warrantyExpiry = today + 10`, GET returns it with `daysUntilExpiry = 10`

**Risk:** Low.

---

### C3 — P3.1.c `GET /api/reports/assignments-by-department` (~1.5 hrs)

**Status doc items:** P3.1 (last third)
**Risk:** Medium. Cosmos `GroupBy` is the same pitfall as P0.0.7; pre-empt by
doing one Count per department.

**Code changes:**

- `Application/Abstractions/IDepartmentRepository.cs`
  - Add `Task<IReadOnlyList<Department>> GetAllActiveAsync(CancellationToken ct = default)`
    (if not already present; reuse `GetAllAsync` if it filters active)
- `Application/Abstractions/IEmployeeRepository.cs`
  - Add `Task<Dictionary<Guid, int>> GetCountByDepartmentAsync(CancellationToken ct = default)`
    (returns deptId → headcount, for the bar-chart y-axis)
- `Application/Abstractions/IAssetAssignmentRepository.cs`
  - Add `Task<Dictionary<Guid, int>> GetActiveCountByDepartmentAsync(CancellationToken ct = default)`
- `Infrastructure/Repositories/{Department,Employee,AssetAssignment}Repository.cs`
  - Implement. For Cosmos, do one query per department (pre-empt the `GroupBy`
    translation issue) and `Task.WhenAll` them.
- `tests/AssetFlow.Tests/Fakes/*.cs` — in-memory variants
- `Application/Queries/ReportQueries.cs`
  - `record GetAssignmentsByDepartmentReportQuery() : IRequest<AssignmentsByDepartmentReportDto>`
- `Application/Handlers/GetAssignmentsByDepartmentReportHandler.cs` (new)
- `Application/Dtos/ReportDtos.cs`
  - `record AssignmentsByDepartmentReportDto(IReadOnlyList<AssignmentsByDepartmentRowDto> Rows)`
  - `record AssignmentsByDepartmentRowDto(Guid DepartmentId, string DepartmentName, int ActiveAssignments, int Headcount)`
- `tests/AssetFlow.Tests/Unit/Application/GetAssignmentsByDepartmentReportHandlerTests.cs` (new)
  - 4 tests: empty org → empty rows, mixed seed → correct counts, department
    with no employees reported with `Headcount = 0` (not omitted), no SaveChanges
- `API/Controllers/ReportsController.cs`
  - `GET /assignments-by-department`
- `API/AssetFlow.API.http` — add the curl example

**Verification:**
- `dotnet test` green (especially the Cosmos `EfRepositoryTests` parity)
- Manual: seed dept + 3 employees + 2 active assignments → row has headcount=3, active=2

**Risk:** Medium. Defensive about Cosmos translation; the test suite
verifies both backends.

---

### C4 — P3.2 `GET /api/dashboard/summary` (role-scoped) (~2 hrs)

**Status doc items:** P3.2
**Risk:** Medium. The existing `GetDashboardSummaryHandler` is Admin-only in
practice (no filter on `IUserContext`). C4 makes it role-aware.

**Code changes:**

- `Application/Handlers/GetDashboardSummaryHandler.cs`
  - Add `IUserContext`, `IEmployeeRepository`, `IAssetAssignmentRepository`,
    `IAssetIssueRepository` (some already in via `_uow`).
  - Role-based scope rules (mirrors the plan's "role-scoped summary stats"):
    - **Admin / Auditor** — see everything (current behaviour, no filter)
    - **Manager** — restrict assets/issues/assignments to direct reports
      (use `GetDirectReportsAsync` + filter)
    - **Employee** — restrict to their own EmployeeId (resolve from
      `IUserContext.UserId` → `ApplicationUser.EmployeeId` → `Employee.Id`)
    - **Anonymous** — 401 (controller-level `[Authorize]` handles this)
  - Surface the scope in the DTO: add `Scope : string` (`"all" / "team" / "self"`)
    so the UI can render the right header.
- `Application/Abstractions/IEmployeeRepository.cs`
  - Add `Task<Employee?> GetByUserIdAsync(string userId, CancellationToken ct = default)`
- `Infrastructure/Repositories/EmployeeRepository.cs`
  - Implement via joining `_db.Employees` to `_db.Users` on `EmployeeId == userId`.
    On SQLite this is a single query; on Cosmos it's two container queries
    (Users container, then Employees container) — acceptable.
- `tests/AssetFlow.Tests/Fakes/FakeEmployeeRepository.cs`
  - Implement `GetByUserIdAsync` as a linear scan of the seeded employees.
- `Application/Dtos/LookupDtos.cs`
  - Add `Scope` to `DashboardSummaryDto`.
- `tests/AssetFlow.Tests/Unit/Application/GetDashboardSummaryHandlerTests.cs` (new —
  may already exist; expand if so)
  - 5 tests:
    1. Admin sees totals across all assets
    2. Manager sees totals filtered to direct reports only
    3. Employee sees totals filtered to their own assignments
    4. Auditor sees totals across all assets (read-only scope = admin scope)
    5. Anonymous → controller returns 401 before handler runs (handler doesn't
       need to test this — `[Authorize]` enforces it)
- `API/Controllers/DashboardController.cs` (new)
  - `[ApiController]`, `[Route("api/dashboard")]`,
    `[Authorize(Policy = AuthorizationPolicies.Authenticated)]`
    (any signed-in user can read; the handler does the role-scoping)
  - `GET /summary` → dispatches `GetDashboardSummaryQuery`
- `API/AssetFlow.API.http` — add curl example + comments explaining the scope rules

**Verification:**
- `dotnet test` green
- Manual: same data, three different user tokens → three different DTO shapes

**Risk:** Medium. The handler logic is the most complex in the project so
far — get the test fixtures right.

---

### C5 — P2.5 wiring: manager-or-admin authorization (~1 hr)

**Status doc items:** P2.5 (loosen authorization)
**Risk:** Low — the handler is already built; this is just an authorization
tightening (currently Admin-only).

**Code changes:**

- `Application/Handlers/GetTeamAssignmentsHandler.cs`
  - Drop the Admin-only check.
  - New rules:
    - **Admin / Auditor** → can fetch any `ManagerId`
    - **Manager** → can fetch their *own* `ManagerId` only (caller's
      `IUserContext.UserId` resolves to an Employee whose `Id` ==
      `request.ManagerId`). Reject with `UnauthorizedAccessException`
      otherwise.
    - **Employee / anonymous** → 403
  - Implement by adding `_userContext.RequireUserId()`, looking up
    `Employee` via `_uow.Employees.GetByUserIdAsync(...)`, comparing
    `employee.Id == request.ManagerId` (for Manager role).
- `tests/AssetFlow.Tests/Unit/Application/GetTeamAssignmentsHandlerTests.cs`
  - Already exists; expand with:
    - Manager querying their own team → 200 with assignments
    - Manager querying a different team → throws `UnauthorizedAccessException`
    - Admin querying anyone's team → 200
    - Auditor (read-only role) → 200 (read access is sufficient)
    - Employee → throws `UnauthorizedAccessException`
- `API/Controllers/` — need a new controller (the endpoint isn't wired yet):
  - `AssignmentsController.cs` (new)
    - `[ApiController]`, `[Route("api/assignments")]`,
      `[Authorize(Policy = AuthorizationPolicies.Authenticated)]`
    - `GET /team/{managerId:guid}` → dispatches `GetTeamAssignmentsQuery(managerId)`
    - The original plan also lists `GET /my` (own current assignments) and
      `GET /` (Admin/Auditor all-active) — both fit here cleanly. Land
      `GET /team/{managerId:guid}` only in this commit; `GET /my` and
      `GET /` come in C7.
- `API/AssetFlow.API.http` — add curl example

**Verification:**
- `dotnet test` green
- Manual: login as a Manager, GET /api/assignments/team/{own-id} → 200;
  GET /api/assignments/team/{other-id} → 403

**Risk:** Low.

---

### C6 — P3.3 paging refactor for `GetIssues` (~1 hr)

**Status doc items:** P3.3
**Risk:** Low — the repo is small and SQLite tests already use paging.

**Code changes:**

- `Application/Abstractions/IAssetIssueRepository.cs`
  - Verify the existing `GetIssuesPagedAsync(AssetIssueStatus?, Guid?, int, int)` is already
    there. If yes, this commit is a no-op on the repo.
  - If not, add it: `_db.AssetIssues.Where(...).OrderByDescending(i => i.ReportedAt).Skip(...).Take(...).ToListAsync(ct)`
- `Application/Handlers/GetIssuesHandler.cs`
  - Verify it already calls the paged repo method + a parallel
    `GetIssuesCountAsync(...)`. If yes, no change.
  - If not, refactor.
- `tests/AssetFlow.Tests/Integration/Persistence/EfRepositoryTests.cs`
  - Add `GetIssuesHandler_Pagination_PushesSkipTakeIntoRepo` if the underlying
    repo method is new; skip if the audit shows it's already in place.

**Likely outcome:** No code changes. This is an audit-and-confirm commit
that closes P3.3 with a doc note.

**Verification:**
- `dotnet test` green

**Risk:** Low (possibly zero work).

---

### C7 — Final wire-up + integration tests for C1–C5 (~2 hrs)

**Status doc items:** P3.4 closure, plus the dangling `GET /api/assignments/my` and `GET /api/assignments`

**Code changes:**

- `API/Controllers/AssignmentsController.cs` (extend)
  - `GET /my` → resolves caller's EmployeeId via `IUserContext`, fetches
    active assignments for that EmployeeId, returns `IReadOnlyList<AssetAssignmentDto>`
  - `GET /` → Admin/Auditor only (use `[Authorize(Policy = AuthorizationPolicies.AdminOrAuditor)]`
    at the action level, not the controller — default is `Authenticated`)
  - `GET /team/{managerId:guid}` from C5
- `tests/AssetFlow.Tests/Integration/Api/ReportsControllerIntegrationTests.cs` (new)
  - 6 tests:
    - 200 + correct shape for `assets-by-status` (Admin)
    - 403 for `assets-by-status` as Employee
    - 401 anonymous for `assets-by-status`
    - 200 + correct rows for `warranty-expiring` (default 30 days, Admin)
    - 200 + correct rows for `assignments-by-department` (Admin)
    - 403 for `assignments-by-department` as Manager
- `tests/AssetFlow.Tests/Integration/Api/DashboardControllerIntegrationTests.cs` (new)
  - 4 tests: Admin/Manager/Employee/Auditor scope each return the right
    shape (use seeded users; assert `scope` field + counts).
- `tests/AssetFlow.Tests/Integration/Api/AssignmentsControllerIntegrationTests.cs` (new)
  - 5 tests:
    - Manager can GET `/team/{own-id}` → 200
    - Manager cannot GET `/team/{other-id}` → 403
    - Admin can GET `/team/{any-id}` → 200
    - Employee can GET `/my` → 200, only own assignments
    - Employee GET `/` → 403 (AdminOrAuditor policy)
- `AssetFlow.API.http` — every new endpoint documented

**Verification:**
- `dotnet test` — full suite green, target ~310+ tests passing

**Risk:** Medium. Integration tests with the Cosmos fixture are slower
than unit tests; budget 5–10s extra per test class.

---

### C8 — Status + plan doc sweep (~30 min)

**Doc changes:**

- `docs/AssetFlow_STATUS.md`
  - Headline table: Phase 4 → ~60% (controllers exist for assets + 4
    lookups + reports + dashboard), Phase 6 → ~85%
  - Section 2 Phase 4 list — add Reports + Dashboard + Assignments controllers
  - P3 ✅ all done
  - "Next" → P4 Angular foundation
- `docs/AssetFlow_Project_Plan.md`
  - `/api/reports/*` and `/api/dashboard/summary` rows already in the
    endpoint table — confirm they're up to date
  - `/api/assignments/my`, `/api/assignments/team/{managerId}`, `/api/assignments/`
    rows added to the table
- `docs/AssetFlow_Pass_C_Plan.md` — append a "Lessons learned" section
  before commit (only surprises / decisions worth capturing).

**Verification:**
- `git log --oneline -10` shows 8 well-named commits (C1…C8)
- Final `dotnet test` run

**Risk:** Low.

---

## Updated effort estimate

| Step | Time | Risk |
|---|---|---|
| C1 — assets-by-status | 45 min | Low |
| C2 — warranty-expiring | 45 min | Low |
| C3 — assignments-by-department | 1.5 hrs | Medium |
| C4 — dashboard (role-scoped) | 2 hrs | Medium |
| C5 — P2.5 wiring | 1 hr | Low |
| C6 — paging refactor | 1 hr (likely 0 min) | Low |
| C7 — integration tests + assignments wire-up | 2 hrs | Medium |
| C8 — doc sweep | 30 min | Low |
| **Total** | **~8–9 hrs** | |

Up from the original ~2–3 day estimate because C4 (role-scoped dashboard)
and C7 (integration tests × 3 controllers × multiple roles) are the
genuinely hard bits. C6 may be a no-op — confirmed at start of that commit.

## Recommended session split

- **Session 1:** C1 + C2 + C3 (reporting endpoints — read-only, ~3 hrs)
- **Session 2:** C4 + C5 (dashboard + P2.5 wiring — the meatier business
  logic, ~3 hrs)
- **Session 3:** C6 (audit, possibly no-op) + C7 (integration tests) + C8
  (docs) — ~3.5 hrs

Each session ends with `dotnet test` green, so a context switch mid-session
is safe.

## Key design decisions captured up front

1. **`WithinDays` default is 30** for `warranty-expiring` — matches the
   plan's "warranty-expiring" framing and is a common SaaS default
   (Linear, Jira all use 30).
2. **Dashboard scope surfaced as a string field**, not a discriminator
   enum. The UI doesn't need an enum for what is fundamentally a
   display label.
3. **`GET /api/assignments/team/{managerId}` exposes the manager id in
   the URL**, not as a query param. This is RESTful (the resource is
   "the team") and matches the plan's endpoint table. The 403 check
   inside the handler is the security boundary — the URL is not.
4. **Cosmos `GroupBy` is forbidden across the whole P3 surface** — every
   aggregation is a per-key `Count` `Task.WhenAll`'d together. Same
   pattern as P0.0.7.
5. **No `GET /api/dashboard/team` endpoint** — that's `GET /api/assignments/team/{managerId}`
   with `GET /api/dashboard/summary` providing the matching counts.
   Two endpoints, one for the list, one for the cards. Keeps the
   dashboard fast.

---

## Lessons learned (added after Pass C landed)

These are the surprises / decisions worth capturing — not in the plan
above, but worth knowing for the next pass.

1. **C6 audit confirmed the spec was already in place** — `GetFilteredPagedAsync`
   + `GetFilteredCountAsync` were already wired into `GetIssuesHandler` and
   the EF repository, and `WithPagination_ShouldRespectPageNumberAndSize`
   already exercised the boundaries. Skip/Take was pushed to the store
   correctly. No code change. Lesson: audit before refactoring; the plan
   labelled this as "likely no-op" and it was.
2. **DateTimeOffset cannot be `ORDER BY`'d on SQLite** — surfaced first
   in C6 (when attempting a new integration test for Skip/Take) and
   recurred in C7 (the new `GetActiveByEmployeeIdAsync`,
   `GetAllActiveAsync`, and the existing `GetActiveByEmployeeIdsAsync`
   all ordered by `AssignedAt`). The fix was to move the `.OrderByDescending(a => a.AssignedAt)`
   out of the SQL pipeline and into the in-memory result. List sizes are
   bounded (per-team / per-employee / per-page) so the cost is negligible.
   Worth filing as a global pattern: **avoid `OrderBy(DateTimeOffset)` in
   EF queries that must run on the SQLite fallback.** Apply the same fix
   the next time someone touches the asset / issue / maintenance repos
   if they add a DateTimeOffset ORDER BY.
3. **`TestAuthHelper.CreateClientAsAsync(role, employeeId?)` is the
   right abstraction for role-based integration tests** — before C7,
   every controller integration test would have needed its own
   `SeedAdminUserAsync`-style bootstrap for each role. Pulling the
   "seed user + login + attach Bearer" pattern into a single helper
   collapsed ~30 lines of setup per test into one line. The
   `employeeId` parameter threads the `ApplicationUser.EmployeeId` link
   through so the dashboard / `/my` / `/team` endpoints can resolve the
   caller's Employee row without each test re-implementing the
   cross-store lookup.
4. **The dashboard "unknown" scope was originally leaking org-wide
   counts** — the handler routed `scope == "unknown"` through the
   same `GetCountByStatusAsync` path as `isUnscoped`, so an
   authenticated-but-unlinked caller could see real org totals while
   being told the scope was "unknown" (a UI hint, not a security
   boundary). Fixed in C4: the unknown branch now returns zeros.
   Lesson: when adding a "scope" field for UI hints, also gate the
   data access — string fields aren't security boundaries.
5. **P3.4 only took the wire-up, not the full spec from the original
   plan** — the plan listed `GET /api/assignments/my` and `GET /api/assignments`
   in the endpoint table but the actual handlers/queries weren't
   landed until C7. Wire-up and the integration tests ended up
   bundled into one commit because they were inseparable (you can't
   integration-test an endpoint that doesn't exist). Splitting them
   would have left broken `main` for one commit.
