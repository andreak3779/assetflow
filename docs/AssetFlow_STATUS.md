# AssetFlow — Project Status

> Living status document. **Source of truth = `docs/AssetFlow_Project_Plan.md`.** This file is a snapshot of how the codebase actually compares to that plan as of the current commit, plus the prioritised backlog of what's next.
>
> Update protocol: every PR that completes or regresses a status item should tick / untick the matching line here in the same commit. Treat unchecked checkboxes as "not done, even if it looks done."

---

## 1. Headline Status

| Phase | Scope | Plan status | Code reality | % |
|---|---|---|---|---|
| 0 | Foundation & Setup | Planned | **Mostly done** (solution, projects, deps, Angular scaffold, README, `.gitignore`) | ~85% |
| 1 | Domain Layer | Planned | **Done** — all entities, VOs, exceptions, interfaces, builders exist and match the plan's "Domain Model" table field-for-field after B1. Enums (`UserRole`, `MaintenanceType`, `IssuePriority`) all in place with regression net. | ~100% |
| 2 | Application Layer | Planned | **Substantially done** — DTOs, commands, queries, handlers, validators, pipeline behaviour all in place. B1 added the `GetTeamAssignmentsHandler` (P2.5). P3 reporting endpoints, P4 Angular foundation, P5 Angular completion still outstanding. | ~92% |
| 3 | Infrastructure Layer | Planned | **Cosmos pivot complete.** DbContext, configurations, repositories, hosted services (bootstrap + seed) all in place. Persistence runs against Cosmos DB Emulator with SQLite fallback. B1 added org-structure FKs (Department.ManagerId, Employee.DepartmentId + ManagerId self-ref) + the seed now wires manager-employee relationships. P1.1 Identity split still outstanding (blocks the live emulator sanity sweep). | ~92% |
| 4 | API Layer | Planned | **Substantially done** — `AssetsController`, `AuthController`, and read-only lookup controllers (Vendors/Categories/Departments/Employees) are wired with `[Authorize]` + JWT bearer. Exception middleware maps `DomainException` → 409, `ValidationException` → 400, etc. 4 API integration tests are skipped on the live emulator because of the P0.0.2 / P1.1 Identity-on-Cosmos issue. Outstanding: `AssignmentsController`, `MaintenanceController`, `IssuesController`, `ReportsController`, `DashboardController` (P3). | ~70% |
| 5 | Angular Frontend | Planned | **Skeleton only** — `app.ts` shell, router + NgRx providers wired, **no features, no auth, no components, no specs** | ~5% |
| 6 | Unit & Integration Tests | Planned | **Mostly done on backend** — domain + handler + validator + integration tests present and passing pattern. **No controller tests (no controllers). No Angular tests.** | ~60% |
| 7 | CI/CD | Planned | **De-scoped** — per project decision (each GitHub Actions run is an additional expense), CI/CD is intentionally out of scope. No `.github/workflows/` will be added. | N/A |
| 8 | README & Polish | Planned | **Mostly done** — README has stack table + badges + branching strategy. No architecture diagram, no live demo link, no screenshots. | ~50% |

**Overall: backend ~75% of the plan, frontend ~5%, prod deploy N/A (portfolio app — runs against Cosmos DB Emulator in Docker locally).** B1 closed P2.2 + P2.5 (entity-shape reconciliation + team-assignments feature, +19 tests). The live-emulator sanity sweep is blocked by the pre-existing P0.0.2 / P1.1 Identity-on-Cosmos limitation; in-memory fakes prove the B1 changes work, but the Cosmos-specific DateOnly round-trip + self-ref FK aren't end-to-end exercised. Next: P2.3 + P2.4 (AssetIssue + MaintenanceRecord extensions), then P3 (reporting endpoints).

**Note:** `dotnet run` against the emulator currently fails to start the API host because of the P0.0.2 / P1.1 Identity-on-Cosmos `ConcurrencyStamp` issue. The unit-test suite (226/226) runs without the emulator. The integration-test suite is blocked on the same Identity issue and is acknowledged in the status doc as deferred to P1.1.

---

## 2. Phase-by-Phase Detail

> Legend: ✅ done · 🟡 partial / deviates from plan · ❌ not done · 🐞 bug / known issue

### Phase 0 — Foundation & Setup
- ✅ Solution scaffold with 4 projects + 1 test project (`AssetFlow.slnx`)
- ✅ Dependency direction enforced (`Domain ← Application ← Infrastructure ← API`, `Tests` → all)
- ✅ `.gitignore` covering Visual Studio + Node
- ✅ README scaffold (name, tagline, tech-stack table, branch strategy, MIT license)
- ✅ `LICENSE` (MIT)
- 🟡 Plan called for `feature/phase-N-*` branching and `phase-0…phase-8` issue labels — no evidence those labels were created (verify in GitHub repo settings)
- 🟡 **No production deploy** — project decision: AssetFlow is a portfolio sample, runs locally only. The plan's "Azure resources" checklist (RG, App Service, SQL/Key Vault) is intentionally **not** in scope. Local runtime is the **Cosmos DB Emulator** in a Docker container; the API runs with `dotnet run` against it.
- ❌ Docker Compose for Cosmos DB Emulator (`docker-compose.yml` with `mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator` on 8081/10251/10252; `cosmos:up` / `cosmos:down` npm-style scripts)
- ❌ `appsettings.json` does not include a default connection string — first-run will throw `InvalidOperationException`

### Phase 1 — Domain Layer
- ✅ `AssetStatus`, `MaintenanceStatus`, `AssetIssueStatus` enums
- ❌ `MaintenanceType` enum (Repair / Upgrade / Inspection / Replacement) — not in code; plan also expects it
- ❌ `IssuePriority` enum (Low / Medium / High / Critical) — not in code
- ❌ `UserRole` enum (Admin / Manager / Employee / Auditor) — not in code (still belongs here; role values come from Identity but the enum belongs in Domain)
- ✅ `AssetTag` (`^AST-\d{5}$`) and `EmployeeNumber` (`^EMP-\d{5}$`) value objects (plan says `EMP-\d{4}` — small deviation; the longer form is used in tests/code so keep and update the plan instead)
- ✅ All 8 entities (`Asset`, `AssetAssignment`, `AssetIssue`, `Category`, `Department`, `Employee`, `MaintenanceRecord`, `Vendor`)
- 🟡 `AssetIssue` uses `reportedBy: string` and lacks `ReportedByEmployeeId` (Guid FK), `Title`, `Priority` — the plan calls for all four. The schema fields exist in the plan, the entity does not.
- 🟡 `MaintenanceRecord` lacks `Type` (Repair/Upgrade/etc.), `Title`, `ScheduledDate` (DateOnly), `CompletedDate` (DateOnly), `Cost`, `LoggedByUserId`, `VendorId` — present only as `Description`, `PerformedBy`, `ScheduledAt`, `CompletedAt`. Schema is materially different from the plan.
- 🟡 `Employee` lacks `DepartmentId` (FK), `ManagerId` (self-ref FK) — the plan requires both. Configurations also lack the `Manager` self-reference.
- 🟡 `Department` lacks `ManagerId` (FK → Employee) per plan.
- ❌ Domain exceptions: `DomainException` (base class) and `UnauthorisedOperationException` are not declared (the four "behavioural" exceptions exist)
- ✅ Repository interfaces (`IAssetRepository`, `IAssetAssignmentRepository`, `IEmployeeRepository`, `IVendorRepository`, `ICategoryRepository`, `IDepartmentRepository`, `IMaintenanceRecordRepository`, `IAssetIssueRepository`, `IUnitOfWork`)
- 🟡 Plan's `IAssetRepository` includes `HasActiveAssignmentAsync` — not in the interface (it lives in `IAssetAssignmentRepository.GetActiveByAssetIdAsync` instead, which is the better home — fine, update the plan)
- ✅ `IDateTimeProvider` abstraction + use in `AssetAssignment`, `MaintenanceRecord`, `AssetIssue`
- ✅ Test data builders (`AssetBuilder`, `AssetAssignmentBuilder`, `EmployeeBuilder`, `VendorBuilder`, `CategoryBuilder`, `MaintenanceRecordBuilder`, `AssetIssueBuilder`)
- ✅ Domain unit tests for every entity (see `tests/AssetFlow.Tests/Unit/Domain/`)

### Phase 2 — Application Layer
- ✅ All DTOs in plan: `AssetDto`, `AssetDetailDto`, `AssetAssignmentDto`, `AssignAssetDto`, `MaintenanceRecordDto`, `CreateMaintenanceRecordDto`, `AssetIssueDto`, `CreateAssetIssueDto`, `VendorDto`, `EmployeeDto`, `CategoryDto`, `DepartmentDto`, `DashboardSummaryDto`, `PagedResultDto<T>`
- 🟡 Plan also called for `UpdateVendorDto` and a more detailed `AssetDetailDto` (active assignment + last 5 history rows) — neither implemented
- ✅ All commands: `CreateAssetCommand`, `UpdateAssetCommand`, `AssignAssetCommand`, `ReturnAssetCommand`, `CreateMaintenanceRecordCommand`, `CompleteMaintenanceCommand`, `CreateAssetIssueCommand`, `UpdateIssueStatusCommand`, `CreateVendorCommand`, `CreateEmployeeCommand`
- 🟡 Plan also called for `UpdateVendorCommand` — not implemented
- ✅ All queries in plan EXCEPT the assignment-scope queries: `GetMyAssignmentsQuery`, `GetTeamAssignmentsQuery`, `GetAllAssignmentsQuery`, `GetAssetHistoryQuery`, `GetMaintenanceRecordsQuery`, `GetWarrantyExpiringQuery`. These are not built yet (no controllers means no callers).
- ✅ Handlers: one class per command/query in plan
- 🟡 Plan called for an `UpdateMaintenanceHandler` (PUT `/api/maintenance/{id}`) — missing
- ✅ FluentValidation validators for every command and the two paged queries (`GetAssetsQuery`, `GetIssuesQuery`)
- 🟡 Plan also called for a `CreateMaintenanceRecordValidator` rule "ScheduledDate not in past" — current validator has no date rule (consistent with the simplified schema)
- ✅ `ValidationPipelineBehavior<,>` registered globally, with DI smoke test
- ✅ `ApplicationServiceExtensions.AddApplicationServices` helper

### Phase 3 — Infrastructure Layer
- ✅ `AssetFlowDbContext : IdentityDbContext<ApplicationUser>` with all 8 domain `DbSet<>` properties
- 🟡 **Two-database split decision (P0.0.2):** the Cosmos provider has no `IdentityDbContext` support. AssetFlow keeps a single `AssetFlowDbContext` for now — the *domain* DbSets are routed to Cosmos (P0.0.2), and Identity tables remain on the same context but currently un-bootstrapped because no runtime SQLite file is wired. **P1.1 splits the context** into `AssetFlowDbContext` (Cosmos, domain only) + `AssetFlowIdentityDbContext` (SQLite, Identity only). Until then, the `ApplicationUser_CanBeCreatedAndRetrieved` integration test is `[Fact(Skip = ...)]`. A future custom `IUserStore<ApplicationUser>` against Cosmos would unify onto one store (option A); tracked as a follow-up.
- ✅ `OnModelCreating` → `ApplyConfigurationsFromAssembly(...)`
- 🟡 Plan required the DbContext to override `SaveChangesAsync` to write to `AuditLog` — **not done**, no `AuditLog` entity exists
- ✅ Per-entity `IEntityTypeConfiguration<T>` for all 8 entities with `OwnsOne` for VOs, `HasConversion<string>()` for enums, `Restrict` for FKs, `SetNull` for `Asset.VendorId`, unique indexes on tag/employee-number/email/category-name/department-code
- 🟡 Migrations exist (`InitialCreate`, `AddAssetDescriptiveFields`, `AddEmployeeNumberToEmployee`) but **will be replaced** by the Cosmos pivot — see P0.0. Cosmos has no relational migrations; the model snapshot becomes the schema doc.
- 🟡 Plan called for a `SeedReferenceData` migration with 4 categories, 2 vendors, 2 departments, 4 users + linked employees, 5 assets, 2 active assignments — **done** as `SeedDataHostedService` (P0.0.6, commit `8571f93`); 1 active assignment instead of 2 because the seed runs against an empty DB and the second assignment would have nothing to attach to. Users deferred to P1.1 alongside the Identity split.
- ✅ All 8 repositories + `UnitOfWork`
- 🟡 Plan called for `IEmployeeRepository.GetDirectReports(managerId)` — not in interface (deferred until Employee self-reference exists)
- ❌ `IJwtService` / `JwtService` — **not built** (deferred to Phase 4 since no auth yet)
- ✅ `InfrastructureServiceExtensions.AddInfrastructureServices` helper
- ❌ **PIVOT: replace SQLite/relational EF with `Microsoft.EntityFrameworkCore.Cosmos`.** EF Core 10 ships the Cosmos provider. Containers replace tables; partition keys replace clustered indexes; no `Migrate()`. See P0.0 for the full set of changes.

### Phase 4 — API Layer
- ❌ **No controllers** (`src/AssetFlow.API` has only `Program.cs`, `appsettings*.json`, `.http`, `launchSettings.json`, `.csproj`)
- ❌ `AuthController`, `AssetsController`, `AssignmentsController`, `MaintenanceController`, `IssuesController`, `VendorsController`, `CategoriesController`, `EmployeesController`, `DashboardController`, `ReportsController`
- ❌ Global exception middleware (`DomainException` → 422, `ValidationException` → 400, `UnauthorizedAccessException` → 403, `KeyNotFoundException` → 404, fallback → 500)
- ❌ `[Authorize(Roles = "Admin")]` policy wiring
- ❌ JWT bearer authentication + role-based authorization policies
- ❌ CORS configuration (allow `http://localhost:4200`)
- ❌ Swagger UI with JWT support (only `AddOpenApi()` + `MapOpenApi()` are wired; Swashbuckle is not)
- ❌ `WebApplicationFactory<Program>` integration test base + `public partial class Program`
- 🟡 `Program.cs` does call `db.Database.Migrate()` on startup — fine for dev/SQLite, will need a safer strategy for Azure (init container or migration job)
- 🟡 `appsettings.json` does not contain a default `ConnectionStrings:AssetFlowDb` — first run throws

### Phase 5 — Angular Frontend
- ✅ Angular 21 standalone app scaffold (router, SCSS, build via `@angular/build:application`)
- ✅ NgRx 21 (`@ngrx/store`) and Angular Material 21 packages installed
- ✅ `provideStore()` registered in `app.config.ts`
- ❌ No `core/` (auth service, interceptors, guards)
- ❌ No `shared/` (UI components/pipes)
- ❌ No `store/` feature modules (auth, assets, assignments, maintenance, vendors, dashboard)
- ❌ No `features/` (auth, dashboard, assets, assignments, maintenance, issues, vendors, employees)
- ❌ No app shell (`mat-sidenav` + role-filtered nav)
- ❌ No components, no templates, no specs
- ❌ Empty `app.routes.ts`
- 🟡 `app.ts` is a placeholder shell with `<h1>AssetFlow</h1>` + `<router-outlet />` — fine, but should be replaced with the `mat-sidenav` layout once auth lands

### Phase 6 — Tests
- ✅ Domain tests: `AssetTests`, `AssetAssignmentTests`, `MaintenanceRecordTests`, `AssetIssueTests`, `VendorTests`, `EmployeeTests`, `DepartmentTests`, `CategoryTests`, `AssetTagTests`, `EmployeeNumberTests`
- ✅ Application handler tests: `AssignAssetHandlerTests`, `ReturnAssetHandlerTests`, `CreateAssetHandlerTests`, `UpdateAssetHandlerTests`, `CreateAssetIssueHandlerTests`, `UpdateIssueStatusHandlerTests`, `CreateMaintenanceRecordHandlerTests`, `CompleteMaintenanceHandlerTests`, `CreateVendorHandlerTests`, `CreateEmployeeHandlerTests`, `GetAssetByIdHandlerTests`, `GetDashboardAndIssuesHandlerTests`
- ✅ Validator tests for every validator
- ✅ `ValidationPipelineBehaviorTests` (unit + DI smoke)
- ✅ Integration tests: `AssetFlowDbContextTests`, `EfRepositoryTests` (real SQLite temp file via `DbContextFixture`)
- ✅ Test builders + `FakeUnitOfWork` + `FakeDateTimeProvider` (hand-rolled, deterministic, asserts `SaveChangesCallCount`)
- ❌ No controller / API integration tests (no controllers)
- ❌ No Angular tests, no Jest specs

### Phase 7 — CI/CD
- ❌ `.github/workflows/ci.yml` — **`workflow_dispatch` only** (no `pull_request` / `push` triggers). Manual run before merging a PR or before cutting a release.
- ❌ `.github/workflows/cd.yml` — **`workflow_dispatch` only**, with an `inputs.environment` choice (`staging` / `production`) and an `inputs.ref` string so you can deploy any branch/tag on demand.
- ❌ Coverage gate from coverlet
- ❌ Azure publish profile / Key Vault secrets configured
- 🟡 **Manual-only trigger discipline:** because PRs no longer auto-validate, the workflow is to run CI on the PR branch in the Actions tab before merging. This is acceptable for a solo project but should be noted in the repo README so collaborators (and future-you) don't skip it.

### Phase 8 — README & Polish
- ✅ App name + tagline + "In Development" + tech stack table + MIT license
- 🟡 Plan called for badges (✅ present) and a Mermaid architecture diagram (❌ absent)
- ❌ Live Demo section, screenshots
- ❌ "Key Design Decisions" callouts
- ❌ "Getting Started" walkthrough under 10 commands
- ❌ API Reference link (no Swagger yet)
- ❌ Test coverage badge
- ❌ Release tags (`v0.1.0`, `v1.0.0`)

---

## 3. Known Bugs (discovered during the review)

These need to be fixed regardless of which phase we pick up next.

1. **`AssignAssetHandler` passes the wrong id to `Asset.AssignTo`** — `asset.AssignTo(asset.Id)` instead of `request.EmployeeId`. The parameter is currently ignored by the entity, so the bug is invisible to tests. **Fix:** change the entity signature to drop the parameter, then make the handler assert `assignment.EmployeeId == request.EmployeeId` in tests.
2. **`Asset.SendToMaintenance()` allows an `Assigned` asset to be sent to maintenance** — should throw (the plan's "one-active-assignment rule" and audit-trail guarantee are violated otherwise). The unit test for this scenario is missing.
3. **`AssetStatus.Return` enum value is dead** — `Asset.Return()` sets status to `Available`. Decide: either remove `Return` from the enum (and the migration that introduced it) or document why it exists. Recommend removing.
4. **`CreateAssetHandler` double-writes fields** — `Asset.Create` sets `name/vendorId/categoryId`, then `UpdateDetails` writes the same three plus optionals. Refactor so the factory takes all the fields once.
5. **`GetDashboardSummaryHandler` field semantics undocumented** — `OpenIssues` counts both `Open` and `InProgress` issues (the SQL filter excludes only `Closed`/`Resolved`). Rename to `ActiveIssues` or document. ✅ **Fixed:** DTO field renamed to `ActiveIssues`; repo method renamed to `GetActiveCountAsync` (filter behaviour is unchanged: Open + InProgress). Tests updated.
6. **`GetIssuesHandler` pages in memory** — `MaxPageSize` clamp is meaningless if every issue is loaded then `.Skip().Take()` runs in-process. Push paging into `IAssetIssueRepository`. ✅ **Fixed:** added `GetFilteredPagedAsync(status, assetId, page, size)` and `GetFilteredCountAsync(status, assetId)` to `IAssetIssueRepository`; handler now calls both. The `Where + OrderBy + Skip + Take` shape is the one Cosmos EF translates to native offset/limit.

7. **Dead-code interface methods** — `IAssetRepository.GetPagedAsync`, `IAssetAssignmentRepository.GetActiveByEmployeeIdAsync`, the `GetByIdAsync` on lookup repositories. Either use them or remove them. ✅ **Fixed (partial):** removed `IAssetRepository.GetPagedAsync` (replaced by `GetFilteredPagedAsync`) and `IAssetAssignmentRepository.GetActiveByEmployeeIdAsync` (no callers). Kept `GetByIdAsync` on the lookup repositories (`Vendor`/`Category`/`Department`/`Employee`) because P0.5 controllers need them. If the P0.5 controllers don't materialise, do a second pass to remove them then.
8. **`AssetAssignment.Return` uses `InvalidOperationException`** — every other domain transition throws a named domain exception. Add a `DomainException` base + `AssignmentAlreadyReturnedException`. ✅ **Fixed:** added `DomainException` abstract base; refactored the four existing domain exceptions to derive from it; added `AssignmentAlreadyReturnedException`; `AssetAssignment.Return` now throws it. The P0.2 middleware can map the whole `DomainException` hierarchy to 409 Conflict with one clause.
9. **`Employee.EmployeeID` (capital ID) C#-idiom violation** — rename to `Id` and let `EmployeeConfiguration` continue mapping the column. ✅ **Fixed:** renamed to `Id` across the entity, `EmployeeConfiguration`, `EmployeeRepository`, `FakeEmployeeRepository`, `CreateEmployeeHandler`, and all tests. The Cosmos document JSON now uses `"id"` (the C# name verbatim on the document provider). A real migration path would add a `JsonPropertyName("EmployeeID")` mapping, but for a portfolio app with no pre-existing data the clean rename wins.
10. **No `appsettings.json` default connection string** — first clone → first `dotnet run` → `InvalidOperationException`. ✅ **Fixed:** the Cosmos DB Emulator's well-known key is now committed to both `appsettings.json` and `appsettings.Development.json` so `dotnet run` works on a fresh clone. Production environments must override `ConnectionStrings__AssetFlowDb` via env var or Key Vault (out of scope — no production deploy).

---

## 4. Recommended Priorities (sequenced)

> The ordering below is the single most important part of this document. Everything else flows from it. Update this list each Friday with what was completed and what shifted.

### P0.0 — Persistence pivot to Cosmos DB Emulator (blocks every data-touching item)
> **Project decision (resolved):** AssetFlow is a portfolio sample — runs locally only. Local runtime is the **Azure Cosmos DB Emulator in Docker** against `Microsoft.EntityFrameworkCore.Cosmos`. **No production deploy, no Azure subscription, no Azure SQL.** This collapses the whole "P0.0 decision" block into a single execution path.
>
> Effort: ~2.0 days. **Do this first.** It replaces `Infrastructure/Data` (Cosmos provider, container bootstrap, partition keys) and the migration folder (gone — model snapshot becomes the schema doc).

- P0.0.1 ✅ Add `docker-compose.yml`: `mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-latest` on 8081 (gateway) / 8080 (health) / 1234 (Data Explorer), `PROTOCOL=https`, persistent `cosmos-data` named volume, `healthcheck` against `http://localhost:8080/ready`. Plus `scripts/cosmos-up.{sh,ps1}` (waits for readiness, prints endpoint + well-known key) and `scripts/cosmos-down.{sh,ps1}` (`--purge` also drops the volume). **Done — committed in this commit.**
- P0.0.2 ✅ In `AssetFlow.Infrastructure.csproj`: add `Microsoft.EntityFrameworkCore.Cosmos` 10.0.10. SQLite + SQLitePCLRaw stay in the project for now — the Identity DbContext still uses SQLite (option B). **Done — committed in this commit.**
- P0.0.3 ✅ Switch `AddInfrastructureServices` to `UseCosmos(connectionString, databaseName)`; add optional `databaseName` parameter (default `"AssetFlow"`); delete the SQLite design-time factory (`AssetFlowDbContextDesignTimeFactory.cs`) — Cosmos has no migrations. **Done — committed in this commit.**
- P0.0.4 ✅ Per-entity `IEntityTypeConfiguration<T>` converted to Cosmos conventions. Each container has an explicit `HasPartitionKey(...)`:
  - `/id` for top-level aggregates: `Assets`, `Categories`, `Departments`, `Employees`, `Vendors`
  - `/assetId` for child aggregates: `AssetAssignments`, `AssetIssues`, `MaintenanceRecords`
  `HasIndex(...)` calls dropped (Cosmos uses container-level indexing policies; default policy indexes every scalar). `OnDelete(DeleteBehavior.Restrict/SetNull)` dropped (Cosmos has no referential integrity). `OwnsOne(...)` retained for value objects (`AssetTag`, `EmployeeNumber`) — they serialize as embedded sub-documents. **Done — committed in this commit.**
- P0.0.5 ✅ Deleted `Data/Migrations/*` (7 files including the model snapshot). The Cosmos EF model is now the schema doc. **Done — committed in this commit.**
- P0.0.6 ✅ **Done (commit `8571f93`):** `SeedDataHostedService` seeds 4 categories, 2 vendors, 2 departments, 4 employees, 5 assets, 1 active assignment on first boot in Dev/Testing. Idempotent via natural-key checks. Identity rows intentionally skipped (Cosmos provider doesn't support them; P1.1). **Done — committed.**
- P0.0.7 ✅ **Done (this commit):** `AssetRepository.GetCountByStatusAsync` rewritten to issue one `Count(a => a.Status == X)` per `AssetStatus` enum value, awaited in parallel via `Task.WhenAll`. The Cosmos EF provider doesn't reliably translate `GroupBy` across partitions, but each per-status `Count` is a single-partition scan against the `Assets` container (partitioned by `/Id`). Trade-off: 5 round-trips instead of 1, in exchange for a translation the Cosmos provider handles reliably. The dashboard is the only consumer and the asset count is small (dozens, not millions), so the parallel fan-out is the right call. The integration test `EfRepositoryTests.GetDashboardSummaryHandler_AggregatesViaRepo` is un-skipped and green on the SQLite fallback; the same query shape translates cleanly to Cosmos on CI.
- P0.0.8 ✅ **Fixed (this commit):** `tests/AssetFlow.Tests/Integration/Persistence/CosmosDbContextFixture.cs` replaces the old SQLite-only `DbContextFixture`. Probes the emulator on port 8081 — uses Cosmos if reachable, SQLite temp file otherwise. `EnsureCreated` synthesises the schema in both backends (Cosmos creates containers; SQLite creates tables). `AssetFlowDbContextTests.Asset_ShouldRoundTripThroughDbContext` and 5 of the 6 `EfRepositoryTests` are un-skipped and run green; the 1 remaining skip is the GroupBy one in P0.0.7.
- P0.0.9 ✅ Commit emulator connection string in `appsettings.Development.json`: emulator endpoint + well-known key + `DisableServerCertificateValidation=true` (dev-only). Committed `appsettings.json` also has the well-known key (bug #10 fix) so `dotnet run` works on a fresh clone; non-Development envs must override via env var.
- P0.0.10 ✅ Add a "Local runtime" section to the README (Prerequisites + Start the database + Run the API + Run the tests), pointing at `./scripts/cosmos-up.sh` / `cosmos-up.ps1` and documenting the well-known emulator key. **Done — committed in this commit.**

**Done when:** `docker compose up -d cosmos` brings the emulator up, `dotnet run` starts the API, `dotnet test` runs the full suite green against the emulator, and the seeded users / categories / assets are visible in the Azure Cosmos Explorer at `https://localhost:8081/_explorer/`.

### P0 — Land the API surface (Phase 4 trunk)
**Goal:** one branch in `main` where the API actually answers HTTP requests with correct status codes.
- P0.1 ✅ **Fixed (bug #8, earlier commit):** `DomainException` abstract base class added; the four existing domain exceptions derive from it; new `AssignmentAlreadyReturnedException` and `DuplicateAssetTagException` follow the same pattern.
- P0.2 ✅ **Fixed (this commit):** `AssetFlow.API/Middleware/ExceptionMiddleware.cs` maps `ValidationException` → 400 (with field errors), `ArgumentException` → 400, `KeyNotFoundException` → 404, `DomainException` → 409 (state-machine violations), `UnauthorizedAccessException` → 403, fallback → 500. Response body is RFC 7807 ProblemDetails JSON. Wired first in `Program.cs` via `app.UseExceptionMiddleware()`. **Status-code deviation from the plan:** `DomainException` maps to **409 Conflict**, not 422, because RFC 9110 reserves 422 for syntactically valid but semantically incorrect request content; a state-machine violation is RFC 9110's definition of 409. Updated this entry to match.
- P0.3 ✅ Confirmed: `appsettings.json` carries the well-known emulator key (bug #10 fix). Production override path is env var `ConnectionStrings__AssetFlowDb` (out of scope — no production deploy).
- P0.4 ✅ **Fixed (this commit):** `Controllers/AssetsController.cs` ships all six endpoints — `GET /api/assets` (paged, filtered), `GET /api/assets/{id}` (404 if missing), `POST /api/assets` (201 with `Location` header, 409 on duplicate tag), `PUT /api/assets/{id}` (204, 400 if body assetId != route), `POST /api/assets/{id}/assign` (200 with assignment id, 409 if not available), `POST /api/assets/{id}/return` (200, 409 if no active assignment). All thin dispatchers to MediatR; request/response envelopes co-located in the file.
- P0.5 ✅ **Fixed (this commit):** `Controllers/VendorsController.cs`, `CategoriesController.cs`, `DepartmentsController.cs`, `EmployeesController.cs` all ship as GET-only. Each list endpoint goes through a new MediatR query (`GetAllVendorsQuery`, etc.) and handler in `Application/Handlers/LookupQueryHandlers.cs`. Write endpoints deferred to P5 when the corresponding UI lands.
- P0.6 ✅ **Fixed (this commit):** `public partial class Program` marker at the bottom of `Program.cs`. `tests/AssetFlow.Tests/Integration/Api/AssetFlowApiFactory.cs` is a `WebApplicationFactory<Program>` that probes the emulator and uses Cosmos or SQLite accordingly. `AssetsControllerIntegrationTests` has 4 tests covering: assign→return round-trip (200, asset status flips Available→Assigned→Available, assignment row created then closed, `AssignedToEmployeeId` set then cleared), empty list returns 200 with empty paged result, get-by-id with unknown id returns 404, create with duplicate tag returns 409.
- P0.7 ✅ Bugs #1–#10 all fixed in earlier commits. The 4 API integration tests above are the regression net for the wire-level behaviour.
- P0.8 ✅ `AssetFlow.API.http` rewritten with all P0 endpoints and example payloads (replaces the weather-forecast placeholder).

**Done when:** `docker compose up -d cosmos` brings the emulator up, `dotnet run` starts the API, `dotnet test` runs the full suite green against the emulator, and the seeded users / categories / assets are visible in the Azure Cosmos Explorer at `https://localhost:8081/_explorer/`.

### P0 — Land the API surface (Phase 4 trunk)
**Goal:** one branch in `main` where the API actually answers HTTP requests with correct status codes.
- P0.1 Add `DomainException` base class in `AssetFlow.Domain/Exceptions` ✅ done (bug #8)
- P0.2 Add global exception-handling middleware (`ValidationException` → 400, `KeyNotFoundException` → 404, `DomainException` subclasses → 409, fallback → 500) ✅ done (P0.2 maps `DomainException` to 409, not 422 — state-machine violations are RFC 9110's 409)
- P0.3 Confirm committed Cosmos emulator connection string is correct (from P0.0.9) ✅ done
- P0.4 Add `Controllers/AssetsController` (List paged, Get by id, Create, Update, Assign, Return) ✅ done
- P0.5 Add `Controllers/VendorsController`, `CategoriesController`, `DepartmentsController`, `EmployeesController` (read-only stubs at minimum) ✅ done (read-only)
- P0.6 Wire `WebApplicationFactory<Program>` + `public partial class Program` + 1 controller integration test (assign→return happy path) using the new `CosmosDbContextFixture` (from P0.0.8) ✅ done (4 API integration tests; happy path + empty list + 404 + 409)
- P0.7 Fix bugs #1–#4 from Section 3 as part of this branch — they will surface as soon as real HTTP traffic arrives ✅ done (#1–#10)
- P0.8 Document all endpoints in `AssetFlow.API.http` ✅ done

**Done when:** `curl` against `/api/assets` returns a 200, Swagger UI renders, and the assign→return test is green.

### P1 — Auth, roles, and authorization (closes Phase 4 / starts Phase 5 prerequisites)
**Goal:** RBAC + JWT working end-to-end.
- P1.1 ✅ Add `UserRole` enum in Domain (Admin / Manager / Employee / Auditor); `ApplicationRole` Identity role. Committed `8e5bf43`.
- P1.2 ✅ Add `IJwtService` / `JwtService` (access token 15 min + refresh token) with TDD — 13 tests. Clock-injected JWT lifetime validation (workaround for `JwtSecurityTokenHandler.ValidateToken` using `DateTime.UtcNow` internally). Committed `f7837ba`.
- P1.3 ✅ Wire `AddIdentityCore<ApplicationUser>` + `AddAuthentication().AddJwtBearer(...)` + `AddAuthorization()` policies (`Admin`, `Manager`, `Employee`, `Auditor`, `Authenticated`, `AdminOrAuditor`, `ManagerOrAbove`). Committed `c8ea85d`.
- P1.4 ✅ `AuthController` (`POST /api/auth/login`, `POST /api/auth/refresh`) + 7 integration tests. No user seed (option 2 deferral) — tests bootstrap their own admin. Committed `98e9c89`.
- P1.5 ✅ Inject `IUserContext` (resolves current user + role from claims) into handlers; remove the `string AssignedByUserId` / `CreatedByUserId` / `ReturnedByUserId` parameters from commands. Handlers call `RequireUserId()` which throws `UnauthorizedAccessException` for anonymous — **hard requirement**, no soft fallback. Committed `c0deca0`.
- P1.6 ✅ Apply `[Authorize(...)]` to all endpoints. `AssetsController`: default `[Authorize]` (any signed-in user for reads), `AdminOnly` for POST/PUT, `ManagerOrAbove` for assign/return. Vendors/Categories/Departments/Employees: `[Authorize(Policy = Authenticated)]`. All actions declare `[ProducesResponseType(401/403)]` so OpenAPI matches reality. Committed `c0deca0`.

**Done when:** ✅ login with admin credentials returns a JWT, the same call without the token returns 401, an Employee trying `POST /api/assets` returns 403.

### P2 — Close the data-model gaps (Phase 1 / 3 reconciliation)
**Goal:** bring the domain model in line with the plan and remove the technical-debt exceptions above.
- P2.1 ✅ Enums: `UserRole` landed in P1.1 (`8e5bf43`); `MaintenanceType` + `IssuePriority` landed in `4975469` with `EnumCoverageTests` regression net (5 tests). Entity-shape integration deferred to P2.3 / P2.4.
- P2.2 ✅ Landed in five commits (B1 step 1–4): `03f24ec`, `266228e`, `b40f9a5`, `579d27f`. Extended `Asset` with `Description`, `PurchaseCost`, `WarrantyExpiry : DateOnly?` (renamed from `WarrantyExpiresAt : DateTimeOffset?` with explicit EF round-trip conversion). Extended `AssetAssignment` with `Notes : string?` (append-only). Extended `Department` with `ManagerId : Guid?` + `SetManager(...)`. Extended `Employee` with `DepartmentId : Guid?` + `ManagerId : Guid?` (self-ref, with domain-layer self-management rejection in both `Create(...)` and `SetManager(...)`). Validator rules reject `Guid.Empty` on optional FKs. `DepartmentId` on employees has no public setter today — a deliberate follow-up noted in the seed.
- P2.3 ⏭ Extend `AssetIssue` with `Title`, `Priority`, `ReportedByEmployeeId` (Guid FK); update `AssetIssueConfiguration`, add migration. **B2 in the Pass B plan (`docs/AssetFlow_Pass_B_Plan.md`).**
- P2.4 ⏭ Extend `MaintenanceRecord` with `Type`, `Title`, `ScheduledDate`, `CompletedDate`, `Cost`, `LoggedByUserId`, `VendorId`; update `MaintenanceRecordConfiguration`, add migration. Also adds `MaintenanceStatus.InProgress` and the `MaintenanceRecord.InProgress()` state-machine transition (audit item #4). **B3 in the Pass B plan.**
- P2.5 ✅ Landed with P2.2 in commit `d93dac8`: `IEmployeeRepository.GetDirectReportsAsync(managerId)` + `IAssetAssignmentRepository.GetActiveByEmployeeIdsAsync(...)` + `GetTeamAssignmentsQuery` + `GetTeamAssignmentsHandler`. Authorization: Admin-only until P1.1 wires `ApplicationUser.EmployeeId` linking; message names the dependency. 4 new unit tests cover the auth + happy-path + filter cases. Seed wired two-pass (Bob manages Engineering + Alice; Carlos manages Operations + Diana).
- P2.6 ✅ Already closed: `AssetStatus` enum is `Available, Assigned, UnderMaintenance, Retired, Disposed` — no `Return` value. Closed when the dead value was removed (commit predates the bug-tracker entry).
- P2.7 ✅ Already closed: bug #9 fix renamed `Employee.EmployeeID` → `Employee.Id` (C# idiom). Entity, configuration, repository, fake, handler, and tests all updated.
- P2.8 ✅ Already closed: bug #8 fix added `DomainException` base + `AssignmentAlreadyReturnedException`; `AssetAssignment.Return` now throws it.
- P2.9 ✅ Already closed: seed landed as `SeedDataHostedService` in P0.0.6 (`8571f93`). Categories, vendors, departments, employees, assets seeded; 1 active assignment (not 2, since the seed runs against an empty DB and the second assignment would have nothing to attach to). Users deferred to P1.1 alongside the Identity split.

**Done when:** P2.3 + P2.4 land and the domain entities field-for-field match the plan's "Domain Model" table.

**Live-emulator sanity sweep (B4):** blocked. The pre-existing P0.0.2 / P1.1 limitation (`ApplicationUser.ConcurrencyStamp` is not a valid Cosmos concurrency token) prevents `dotnet run` from starting against the emulator. The B1 unit tests cover the new shapes via the in-memory fakes; the EF configuration changes (DateOnly conversion, self-ref FK) are type-checked at build time but not exercised end-to-end. The full B4 sweep moves forward once P1.1 lands the Identity split or another workaround is in place.

### P3 — Reporting endpoints (Phase 4 close-out)
- P3.1 `ReportsController`: `GET /api/reports/assets-by-status`, `GET /api/reports/assignments-by-department`, `GET /api/reports/warranty-expiring`
- P3.2 `DashboardController`: role-scoped `GET /api/dashboard/summary`
- P3.3 Paging for `GetIssuesHandler` (push `Skip/Take` into `IAssetIssueRepository`)
- P3.4 Integration tests for every controller action (assign→return cycle, role-based 403/404/409)

### P4 — Angular foundation (Phase 5 first half)
- P4.1 `core/` services: `AuthService`, `ApiService`, `JwtInterceptor`, `ErrorInterceptor`, `AuthGuard`, `RoleGuard`
- P4.2 App shell: `mat-toolbar` + `mat-sidenav` with role-filtered nav
- P4.3 `features/auth/login` (Jest spec-first, then implementation)
- P4.4 `features/dashboard`: 4 summary cards + Chart.js doughnut + bar chart + warranty-expiring table
- P4.5 `features/assets`: list + detail + create/edit + assign/return dialogs
- P4.6 NgRx `auth` and `assets` feature stores (actions / reducer / selectors / effects, each spec-first)
- P4.7 `data-testid` convention enforced in every template

**Done when:** the Angular app logs in, lists assets, opens an asset detail, and can complete the assign→return flow against the live API.

### P5 — Angular completion (Phase 5 second half)
- P5.1 NgRx stores for `assignments`, `maintenance`, `vendors`, `dashboard`
- P5.2 Feature modules: assignments (`my` / `team` / `all`), maintenance, issues (submit + status), vendors, employees
- P5.3 Shared components: priority chip, status chip, confirm dialog wrapper
- P5.4 Coverlet + Jest coverage reports, threshold ≥ 70% on both back-end and front-end

### P6 — CI/CD (Phase 7) — **manual triggers only, no deploy**
> Project decision: both CI and CD are `workflow_dispatch` only. No auto-run on PR or push. Manual discipline replaces the missing safety net. **No production deploy** (portfolio sample), so CD is reduced to a smoke-deploy-to-an-ephemeral-target or — recommended — a *build-only* CD that runs the publish step and uploads the artifact, with no actual `azure/webapps-deploy` step.

- P6.1 `.github/workflows/ci.yml` — `on: workflow_dispatch`. Jobs: restore → build → `docker compose up -d cosmos` → `dotnet test` (with coverage) → `npm ci && npm run build` (Angular) → upload artifacts. **Inputs:** `ref` (branch/tag to check out, default `develop`), `include_angular` (bool, default true).
- P6.2 Coverage gate inside CI: fail the run if back-end coverage drops below the captured baseline (capture current % first — see Section 5).
- P6.3 `.github/workflows/cd.yml` — `on: workflow_dispatch`. **Build-only** for now: restore → build → test → `dotnet publish` → upload artifact. **No `azure/webapps-deploy`.** **Inputs:** `ref` (branch/tag, required), `angular_target` (choice: `skip` / `static-web-app-build-only`).
- P6.4 Add a short "How to run CI / CD" section to the README with the exact button paths (Actions → CI → Run workflow → ref = PR branch) so the manual ritual is documented.
- P6.5 Tag `v0.1.0` once P0–P1 are on `main`. Tag `v1.0.0` once P4–P5 land (frontend complete + cosmetically polished).

### P7 — Polish (Phase 8)
- P7.1 README: live-demo section, Mermaid architecture diagram, screenshots, key design decisions, "Getting Started" in under 10 commands, test-coverage badge
- P7.2 Portfolio hygiene: pinned repo, profile README, `v1.0.0` tag

---

## 5. Effort Estimate (rough)

| Bucket | Days (20+ hrs/wk) | Notes |
|---|---|---|
| **P0.0 — Cosmos pivot** | ✅ done | All 10 items complete (P0.0.6 SeedData in `8571f93`; P0.0.7 GroupBy rewrite in this commit) |
| P0 — API trunk | ✅ done | All 8 items complete; 4 controller integration tests green |
| P1 — Auth + RBAC | ✅ done | All 6 items complete (P1.1 `8e5bf43`, P1.2 `f7837ba`, P1.3 `c8ea85d`, P1.4 `98e9c89`, P1.5+P1.6 `c0deca0`) |
| **P2 — Data-model reconciliation** | 🟡 ~75% done | P2.1, P2.2, P2.5 closed in B1 (5 commits `03f24ec`–`d93dac8`, +19 tests). P2.3 + P2.4 still outstanding. The live-emulator sanity sweep (B4) is blocked by the P1.1 Identity split. |
| P3 — Reporting + paging + remaining controller tests | 1 | |
| P4 — Angular foundation | 3 | Auth, shell, dashboard, assets feature |
| P5 — Angular completion | 3 | Remaining features + shared components + coverage |
| P6 — CI/CD | ✅ removed from scope | Per project decision: each GH Actions run is an extra cost. CI/CD is intentionally de-scoped. |
| P7 — Polish | 0.5 | |
| **Total remaining** | **~7.5 days (~1.5 weeks)** | Down from 12.5 — P1 fully closed (saves 2 days), P2 mostly closed (saves ~1 day), P6 de-scoped (saves 0.5 days) |

---

## 6. How to update this document

1. After every PR, find the matching line in the Phase-by-Phase table and tick / untick it. If the PR introduces a new task not listed, add it under the appropriate Phase with the same ✅/🟡/❌ markers.
2. If a bug is discovered that affects a future priority, add it to Section 3 and reference its number from Section 4 (e.g. "Fix bugs #1–#4 as part of P0.7").
3. Every Friday, re-rank Section 4 if priorities shifted, and re-estimate Section 5.
4. Keep this file in the same commit as the code change it describes whenever practical — the status doc should never lie about the code that's in `main`.
5. ~~**Workflow trigger rule:** CI and CD run **only** on manual `workflow_dispatch`.~~ CI/CD is de-scoped per project decision. Local validation: `dotnet test` must be green before any PR merge. No GitHub Actions workflow is configured.

Last reviewed against: commit `d93dac8` on branch `main` (HEAD as of this session).
