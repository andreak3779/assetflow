# AssetFlow — Project Status

> Living status document. **Source of truth = `docs/AssetFlow_Project_Plan.md`.** This file is a snapshot of how the codebase actually compares to that plan as of the current commit, plus the prioritised backlog of what's next.
>
> Update protocol: every PR that completes or regresses a status item should tick / untick the matching line here in the same commit. Treat unchecked checkboxes as "not done, even if it looks done."

---

## 1. Headline Status

| Phase | Scope | Plan status | Code reality | % |
|---|---|---|---|---|
| 0 | Foundation & Setup | Planned | **Mostly done** (solution, projects, deps, Angular scaffold, README, `.gitignore`) | ~85% |
| 1 | Domain Layer | Planned | **Closed (Pass B complete)** — all plan entities + value objects + exceptions + interfaces + builders exist; `MaintenanceType`, `IssuePriority`, `UserRole` enums landed; org structure (`Employee.DepartmentId`/`ManagerId`, `Department.ManagerId`) and `AssetIssue`/`MaintenanceRecord` extensions landed; `DomainException` base added | ~100% |
| 2 | Application Layer | Planned | **Substantially done** — DTOs, commands, queries, handlers, validators, pipeline behaviour all in place. Commands now derive operator identity from `IUserContext` (P1.5). Maintenance + Issue creation record `LoggedByUserId` / `ReportedByEmployeeId` for audit. P2 close-out landed `UpdateVendorCommand`/`UpdateVendorDto`/`UpdateVendorHandler`, `UpdateMaintenanceCommand`/`UpdateMaintenanceDto`/`UpdateMaintenanceHandler`, enriched `AssetDetailDto` (active assignment + recent 5 assignments). | ~100% |
| 3 | Infrastructure Layer | Planned | **Cosmos pivot complete.** DbContext, configurations, repositories, hosted services (bootstrap + seed) all in place. Persistence runs against Cosmos DB Emulator with SQLite fallback. Identity split (P1.1) fully wired — `AssetFlowIdentityDbContext` bootstraps its schema in `CosmosBootstrapper.EnsureCreatedAsync` so the SQLite test path no longer silently misses Identity tables. P3 close-out landed the `AuditLog` append-only trail + `SaveChangesAsync` override (every Added/Modified/Removed change writes one audit row in the same transaction). | ~100% |
| 4 | API Layer | Planned | **Pass D complete** — `Program.cs` wires DI + JWT bearer + policies; 11 controllers ship (`AuthController`, `AssetsController`, `AssignmentsController`, `MaintenanceController`, `VendorsController`, `CategoriesController`, `DepartmentsController`, `EmployeesController`, `ReportsController`, `DashboardController`, `IssuesController`); global exception middleware maps every exception type to the right status code; OpenAPI spec served in Dev; **62 controller integration tests** cover 200/401/403/404/409 paths across every controller, plus the CORS preflight and credential paths. P2 close-out added `POST /api/vendors`, `PUT /api/vendors/{id}`, `POST /api/maintenance`, `PUT /api/maintenance/{id}` (Admin-only writes). Pass D added `GET /api/issues` + `POST /api/issues` + `POST /api/issues/{id}/status`, plus the latent `AssetIssueRepository` `DateTimeOffset` ORDER BY fix (SQLite fallback was throwing 500 — same in-memory-order pattern as `AssetAssignmentRepository.GetActiveByEmployeeIdsAsync`, P3.4 / C7). P3.7 added the CORS policy, `POST /api/employees`, and `POST /api/maintenance/{id}/complete`. | ~100% |
| 5 | Angular Frontend | Planned | **Foundation landed** — Angular 21 + Material 21 + NgRx 21 packages installed; `app.ts` shell + router + `provideStore()` wired; **P4 design shipped** (`AssetFlow_P4_Angular_Plan.md` + `AssetFlow_P4_Shell_Design.md` + `AssetFlow_P4_Assets_Design.md`); DTO mirrors in `core/api/types.ts`; role helpers in `shared/models/role.ts`. P4 implemented: `core/` (API client, auth service, guards, JWT + error interceptors), `shared/` (status chip, empty state, relative-date pipe), and the routed features (login, app shell, dashboard, asset list + detail). **No NgRx feature stores yet** — state lives in component signals. | ~55% |
| 6 | Unit & Integration Tests | Planned | **Backend green: 417 tests passing, 4 intentional skips.** Domain + handler + validator + integration coverage complete. **62 controller integration tests** (Pass D + Pass C7 + CORS + seeded auth + employees + maintenance) covering every controller with role-based 401/403 paths. P2 close-out added 29 handler tests; Pass D added 7 issue-controller tests + 1 latent repo fix. The dashboard double-count fix added 2 role-scoping regression tests. Angular Jest suite green: **41 specs / 5 suites passing** across auth service, both interceptors, both guards, and the dashboard (5 new dashboard role-gating specs + 3 scope-note specs). | ~95% |
| 7 | CI/CD | Planned | **Not started** — no `.github/workflows/`. **Triggers are `workflow_dispatch` only** (manual run) per project decision — PRs do not auto-validate | 0% |
| 8 | README & Polish | Planned | **Mostly done** — README has stack table + badges + branching strategy. The **architecture document set is complete** (`docs/architecture/` — all 9 docs written, 33 Mermaid diagrams, C4 L1/L2/L3). The root README still lacks an architecture diagram, live demo link, and screenshots. | ~60% |

**Overall: backend ~100% of the plan (Passes B + C + D close the model gap and the reporting/auth surface), frontend ~55% (P4 foundation landed — auth, shell, dashboard, asset list/detail), prod deploy N/A (portfolio app — runs against Cosmos DB Emulator in Docker locally).** Next is P5 — asset write-path dialogs, NgRx feature stores, and the remaining feature pages (assignments, maintenance, issues, vendors, employees).

A working API can boot the host (`dotnet run` in `src/AssetFlow.API`) and serve every controller in `src/AssetFlow.API/Controllers/` (auth + CRUD + reports + dashboard + assignments) — see Phase 4 below. **Nothing in Angular renders beyond the header.**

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
- ✅ Docker Compose for Cosmos DB Emulator (`docker-compose.yml` with `mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator` on 8081/10251/10252; `cosmos:up` / `cosmos:down` npm-style scripts)
- ✅ `appsettings.json` includes a default connection string — first-run works against the emulator without extra configuration

### Phase 1 — Domain Layer
- ✅ `AssetStatus`, `MaintenanceStatus`, `AssetIssueStatus` enums
- ✅ `MaintenanceType` enum (Repair / Upgrade / Inspection / Replacement) — landed in Pass B (P2.1, B3)
- ✅ `IssuePriority` enum (Low / Medium / High / Critical) — landed in Pass B (P2.1, B2)
- ✅ `UserRole` enum (Admin / Manager / Employee / Auditor) — landed in P1.1
- ✅ `AssetTag` (`^AST-\d{5}$`) and `EmployeeNumber` (`^EMP-\d{5}$`) value objects (plan says `EMP-\d{4}` — small deviation; the longer form is used in tests/code so keep and update the plan instead)
- ✅ All 8 entities (`Asset`, `AssetAssignment`, `AssetIssue`, `Category`, `Department`, `Employee`, `MaintenanceRecord`, `Vendor`)
- ✅ `AssetIssue` extended with `Title`, `Priority`, `ReportedByEmployeeId` (FK), `ResolvedByUserId` — landed in Pass B (P2.3 / B2)
- ✅ `MaintenanceRecord` extended with `Type`, `Title`, `ScheduledDate` (DateOnly), `CompletedDate` (DateOnly), `Cost`, `LoggedByUserId`, `VendorId`, `Notes` — landed in Pass B (P2.4 / B3, commit `31a7bb8`). Old `PerformedBy` / `ScheduledAt` / `CompletedAt` / `CancelledAt` removed; `InProgress` lifecycle state added (Audit #4)
- ✅ `Employee` extended with `DepartmentId` (FK) and `ManagerId` (self-ref FK) — landed in Pass B (P2.2)
- ✅ `Department.ManagerId` (FK → Employee) added — landed in Pass B (P2.2)
- ✅ `DomainException` abstract base class added (P0.1, bug #8). The four behavioural domain exceptions derive from it. `UnauthorisedOperationException` deferred — only triggered by intentional misuse, current commands surface `UnauthorizedAccessException` via `IUserContext.RequireUserId()` which the global middleware already maps to 403
- ✅ Repository interfaces (`IAssetRepository`, `IAssetAssignmentRepository`, `IEmployeeRepository`, `IVendorRepository`, `ICategoryRepository`, `IDepartmentRepository`, `IMaintenanceRecordRepository`, `IAssetIssueRepository`, `IUnitOfWork`)
- 🟡 Plan's `IAssetRepository` includes `HasActiveAssignmentAsync` — not in the interface (it lives in `IAssetAssignmentRepository.GetActiveByAssetIdAsync` instead, which is the better home — fine, update the plan)
- ✅ `IDateTimeProvider` abstraction + use in `AssetAssignment`, `MaintenanceRecord`, `AssetIssue`
- ✅ Test data builders (`AssetBuilder`, `AssetAssignmentBuilder`, `EmployeeBuilder`, `VendorBuilder`, `CategoryBuilder`, `MaintenanceRecordBuilder`, `AssetIssueBuilder`)
- ✅ Domain unit tests for every entity (see `tests/AssetFlow.Tests/Unit/Domain/`)

### Phase 2 — Application Layer
- ✅ All DTOs in plan: `AssetDto`, `AssetDetailDto`, `AssetAssignmentDto`, `AssignAssetDto`, `MaintenanceRecordDto`, `CreateMaintenanceRecordDto`, `UpdateMaintenanceDto`, `AssetIssueDto`, `CreateAssetIssueDto`, `VendorDto`, `UpdateVendorDto`, `EmployeeDto`, `CategoryDto`, `DepartmentDto`, `DashboardSummaryDto`, `PagedResultDto<T>`. `AssetDetailDto` enriched with `ActiveAssignment` + `RecentAssignments` (cap 5) so the UI detail page loads in one round-trip.
- ✅ All commands: `CreateAssetCommand`, `UpdateAssetCommand`, `AssignAssetCommand`, `ReturnAssetCommand`, `CreateMaintenanceRecordCommand`, `CompleteMaintenanceCommand`, `UpdateMaintenanceCommand`, `CreateAssetIssueCommand`, `UpdateIssueStatusCommand`, `CreateVendorCommand`, `UpdateVendorCommand`, `CreateEmployeeCommand`
- ✅ All queries in plan: `GetMyAssignmentsQuery`, `GetTeamAssignmentsQuery`, `GetAllActiveAssignmentsQuery`, `GetAssetsByStatusReportQuery`, `GetWarrantyExpiringReportQuery`, `GetAssignmentsByDepartmentReportQuery`, `GetDashboardSummaryQuery`. `GetAssetHistoryQuery`, `GetMaintenanceRecordsQuery` still deferred to P5 (no consumers yet).
- ✅ Handlers: one class per command/query in plan, including `UpdateVendorHandler` and `UpdateMaintenanceHandler` (P2 close-out)
- ✅ FluentValidation validators for every command and the two paged queries (`GetAssetsQuery`, `GetIssuesQuery`). `CreateMaintenanceRecordValidator` enforces the "ScheduledDate not in past" rule.
- ✅ `ValidationPipelineBehavior<,>` registered globally, with DI smoke test
- ✅ `ApplicationServiceExtensions.AddApplicationServices` helper

### Phase 3 — Infrastructure Layer
- ✅ `AssetFlowDbContext : IdentityDbContext<ApplicationUser>` with all 8 domain `DbSet<>` properties
- 🟡 **Two-database split decision (P0.0.2):** the Cosmos provider has no `IdentityDbContext` support. AssetFlow keeps a single `AssetFlowDbContext` for now — the *domain* DbSets are routed to Cosmos (P0.0.2), and Identity tables remain on the same context but currently un-bootstrapped because no runtime SQLite file is wired. **P1.1 splits the context** into `AssetFlowDbContext` (Cosmos, domain only) + `AssetFlowIdentityDbContext` (SQLite, Identity only). Until then, the `ApplicationUser_CanBeCreatedAndRetrieved` integration test is `[Fact(Skip = ...)]`. A future custom `IUserStore<ApplicationUser>` against Cosmos would unify onto one store (option A); tracked as a follow-up.
- ✅ `OnModelCreating` → `ApplyConfigurationsFromAssembly(...)`
- ✅ Plan required the DbContext to override `SaveChangesAsync` to write to `AuditLog` — **done**. The `AuditLog` entity exists (P3.5), and `AssetFlowDbContext.SaveChangesAsync` stamps an append-only row for every Added/Modified/Removed change in the same transaction. `AuditLog` itself is excluded from auditing.
- ✅ Per-entity `IEntityTypeConfiguration<T>` for all 8 entities with `OwnsOne` for VOs, `HasConversion<string>()` for enums, `Restrict` for FKs, `SetNull` for `Asset.VendorId`, unique indexes on tag/employee-number/email/category-name/department-code
- 🟡 Migrations exist (`InitialCreate`, `AddAssetDescriptiveFields`, `AddEmployeeNumberToEmployee`) but **will be replaced** by the Cosmos pivot — see P0.0. Cosmos has no relational migrations; the model snapshot becomes the schema doc.
- 🟡 Plan called for a `SeedReferenceData` migration with 4 categories, 2 vendors, 2 departments, 4 users + linked employees, 5 assets, 2 active assignments — **done** as `SeedDataHostedService` (P0.0.6, commit `8571f93`); 1 active assignment instead of 2 because the seed runs against an empty DB and the second assignment would have nothing to attach to. Users deferred to P1.1 alongside the Identity split.
- ✅ All 8 repositories + `UnitOfWork`
- 🟡 Plan called for `IEmployeeRepository.GetDirectReports(managerId)` — not in interface (deferred until Employee self-reference exists)
- ✅ `IJwtService` / `JwtService` — landed in P1.2 (`f7837ba`)
- ✅ `InfrastructureServiceExtensions.AddInfrastructureServices` helper
- ❌ **PIVOT: replace SQLite/relational EF with `Microsoft.EntityFrameworkCore.Cosmos`.** EF Core 10 ships the Cosmos provider. Containers replace tables; partition keys replace clustered indexes; no `Migrate()`. See P0.0 for the full set of changes.

### Phase 4 — API Layer
- ✅ `AuthController` (`POST /api/auth/login`, `POST /api/auth/refresh`) — committed `98e9c89`
- ✅ `AssetsController` (6 endpoints — list paged, get-by-id, create, update, assign, return)
- ✅ `MaintenanceController` (POST, PUT — Admin only; P2 close-out), `VendorsController` (GET, POST, PUT — P2 close-out), `CategoriesController`, `DepartmentsController`, `EmployeesController`
- ✅ `IssuesController` (`GET /api/issues`, `POST /api/issues`, `POST /api/issues/{id}/status`) — **Pass D**, `a8b5070`. Closes the last P0.5 / P3 gap. Latent `AssetIssueRepository` `DateTimeOffset` ORDER BY fix shipped in the same commit (SQLite fallback was throwing 500 — same in-memory-order pattern as `AssetAssignmentRepository.GetActiveByEmployeeIdsAsync`, P3.4 / C7)
- ✅ `ReportsController` — `GET /api/reports/assets-by-status`, `GET /api/reports/warranty-expiring?withinDays=30`, `GET /api/reports/assignments-by-department` (P3.1, Pass C1–C3)
- ✅ `DashboardController` — `GET /api/dashboard/summary` with role-scoping (`all`/`team`/`self`/`unknown`) (P3.2, Pass C4)
- ✅ `AssignmentsController` — `GET /api/assignments/my`, `GET /api/assignments/team/{managerId}`, `GET /api/assignments` (P2.5 + P3.4, Pass C5 + C7)
- ✅ Global exception middleware (`ValidationException` → 400, `DomainException` → 409, `UnauthorizedAccessException` → 403, `KeyNotFoundException` → 404, `AuthenticationException`/`InvalidJwtException` → 401, fallback → 500)
- ✅ `[Authorize(Policy = ...)]` policy wiring on every controller (`AdminOnly`, `ManagerOrAbove`, `Authenticated`, `AdminOrAuditor`)
- ✅ JWT bearer authentication + role-based authorization policies (P1.3)
- ✅ CORS configuration (allow `http://localhost:4200`)
- 🟡 Swagger UI with JWT support — only `AddOpenApi()` + `MapOpenApi()` are wired; Swashbuckle is not. Dev-only OpenAPI spec at `/openapi/v1.json`.
- ✅ `WebApplicationFactory<Program>` integration test base + `public partial class Program`
- ✅ `AssetFlowApiFactory` (Cosmos-or-SQLite probe) + **62 controller integration tests** (Pass C7 + Pass D + the CORS, seeded-auth, maintenance and employee endpoints)
- ✅ **Pass D coordinated wire change** (`6b97abf`): `JsonStringEnumConverter` registered globally so every enum on the wire is its `ToString()` name (`"High"`, `"Assigned"`, `"Admin"`). `LoginResultDto.Roles` is now `IReadOnlyCollection<string>`; test client uses `TestJson.ReadJsonAsync` to mirror the converter on the deserialiser
- 🟡 `Program.cs` does **not** call `db.Database.Migrate()` — Cosmos has no relational migrations. `CosmosBootstrapper` calls `EnsureCreatedAsync()` instead, which is the Cosmos equivalent. (The SQLite Identity context is bootstrapped the same way.)

### Phase 5 — Angular Frontend
- ✅ Angular 21 standalone app scaffold (router, SCSS, build via `@angular/build:application`)
- ✅ NgRx 21 (`@ngrx/store`) and Angular Material 21 packages installed
- ✅ `provideStore()` registered in `app.config.ts`
- ✅ **P4 foundation shipped** (`2c959a2`): DTO mirrors in `core/api/types.ts`; role helpers in `shared/models/role.ts`; failing-on-purpose spec stubs (`auth.service.spec.ts`, `auth.interceptor.spec.ts`, `auth.guard.spec.ts`, `error.interceptor.spec.ts`, `dashboard.component.spec.ts`); design docs in `docs/AssetFlow_P4_Angular_Plan.md` + `AssetFlow_P4_Shell_Design.md` + `AssetFlow_P4_Assets_Design.md`
- ✅ **P4 implementation landed** (uncommitted): `core/auth/{auth.service,auth.guard,role.guard,auth.interceptor}.ts`; `core/error/{error.service,error.interceptor}.ts`; `core/api/api.service.ts` (full HTTP client over every endpoint); `shared/components/{status-chip,empty-state}.component.ts`; `shared/pipes/relative-date.pipe.ts`; `src/environments/environment.ts` + `proxy.conf.json` (dev-server proxy `/api` → `http://localhost:5273`)
- ✅ **App shell** (`features/shell/shell.component.ts`) — `mat-toolbar` + `mat-sidenav`, role-filtered nav, `BreakpointObserver` responsive drawer, skip-link, logout button
- ✅ **Login** (`features/auth/login.component.ts`) — reactive form with email-format + password-length validation, inline server-error state
- ✅ **Dashboard** (`features/dashboard/dashboard.component.ts`) — 4 summary cards, Chart.js doughnut + bar, warranty-expiring table, "unknown scope" placeholder. The three org-wide report widgets are role-gated to Admin/Auditor (`canViewReports()`), matching the `AdminOrAuditor` policy on `ReportsController` — the cards stay visible for everyone because `/api/dashboard/summary` is open to any authenticated user. Scoped views (`team` / `self`) show an explanatory note, because their `Available` count is legitimately 0 — unassigned inventory isn't attributable to a team
- ✅ **Assets feature** (`features/assets/asset-list.component.ts`, `asset-detail.component.ts`) — paged list with status filter + client-side search, detail view with assignment history
- ✅ `app.routes.ts` populated and wired: `/login` public; `/` → shell behind `authGuard`; `dashboard`, `assets`, `assets/:id` lazy-loaded
- ❌ No `store/` feature modules (auth, assets, assignments, maintenance, vendors, dashboard) — NgRx is registered but the root slice is still empty; state lives in component signals
- ❌ Missing features: assignments, maintenance, issues, vendors, employees (P5)
- ❌ No asset create/edit dialog (`AssetFormDialogComponent`) — P5
- ✅ `app.ts` reduced to a bare `<router-outlet />` — the shell owns the layout now

### Phase 6 — Tests
- ✅ Domain tests: `AssetTests`, `AssetAssignmentTests`, `MaintenanceRecordTests`, `AssetIssueTests`, `VendorTests`, `EmployeeTests`, `DepartmentTests`, `CategoryTests`, `AssetTagTests`, `EmployeeNumberTests`
- ✅ Application handler tests: `AssignAssetHandlerTests`, `ReturnAssetHandlerTests`, `CreateAssetHandlerTests`, `UpdateAssetHandlerTests`, `CreateAssetIssueHandlerTests`, `UpdateIssueStatusHandlerTests`, `CreateMaintenanceRecordHandlerTests`, `CompleteMaintenanceHandlerTests`, `CreateVendorHandlerTests`, `CreateEmployeeHandlerTests`, `GetAssetByIdHandlerTests`, `GetDashboardAndIssuesHandlerTests`
- ✅ Validator tests for every validator
- ✅ `ValidationPipelineBehaviorTests` (unit + DI smoke)
- ✅ Integration tests: `AssetFlowDbContextTests`, `EfRepositoryTests` (real SQLite temp file via `DbContextFixture`)
- ✅ Test builders + `FakeUnitOfWork` + `FakeDateTimeProvider` (hand-rolled, deterministic, asserts `SaveChangesCallCount`)
- ✅ **Controller / API integration tests:** `AssetsControllerIntegrationTests`, `AssignmentsControllerIntegrationTests`, `AuthControllerIntegrationTests`, `DashboardControllerIntegrationTests`, `IssuesControllerIntegrationTests`, `ReportsControllerIntegrationTests`, plus `CorsIntegrationTests`, `SeededAuthIntegrationTests`, `MaintenanceControllerIntegrationTests` and `EmployeesControllerIntegrationTests`. Covers 200 happy paths + 401 anonymous + 403 wrong-role + 404 not-found + 409 conflict where applicable, and the CORS preflight / credential paths. `TestAuthHelper.CreateClientAsAsync(role, employeeId?)` provides role-based auth setup. `TestJson.ReadJsonAsync` mirrors the server's `JsonStringEnumConverter` so test deserialisation matches the wire format.
- ✅ Angular Jest suite green — **41 specs / 5 suites**: `auth.service.spec.ts`, `auth.interceptor.spec.ts`, `auth.guard.spec.ts`, `error.interceptor.spec.ts`, `dashboard.component.spec.ts`. `jest-canvas-mock` + a `ResizeObserver` stub in `setup-jest.ts` unblock Chart.js under jsdom. The dashboard spec now stubs `AuthService` so it can assert the Admin/Auditor-only report widgets are neither requested nor rendered for an Employee or Manager
- 🟡 No specs yet for the new shell / login / asset components — P5

### Phase 7 — CI/CD
- ❌ `.github/workflows/ci.yml` — **`workflow_dispatch` only** (no `pull_request` / `push` triggers). Manual run before merging a PR or before cutting a release.
- ❌ `.github/workflows/cd.yml` — **`workflow_dispatch` only**, with an `inputs.environment` choice (`staging` / `production`) and an `inputs.ref` string so you can deploy any branch/tag on demand.
- ❌ Coverage gate from coverlet
- ❌ Azure publish profile / Key Vault secrets configured
- 🟡 **Manual-only trigger discipline:** because PRs no longer auto-validate, the workflow is to run CI on the PR branch in the Actions tab before merging. This is acceptable for a solo project but should be noted in the repo README so collaborators (and future-you) don't skip it.

### Phase 8 — README & Polish
- ✅ App name + tagline + "In Development" + tech stack table + MIT license
- ✅ Plan called for badges (✅ present) and a Mermaid architecture diagram — the diagram now lives in the **architecture document set** (`docs/architecture/`): 33 Mermaid diagrams across 9 documents, including C4 L1 system context, L2 containers, and L3 back-end components, plus the asset/issue/maintenance state machines, the Cosmos container map, and the full request-lifecycle sequence. The root README still has no inline diagram, so the README-level copy is still outstanding.
- ❌ Live Demo section, screenshots
- ❌ "Key Design Decisions" callouts
- ❌ "Getting Started" walkthrough under 10 commands
- ❌ API Reference link (no Swagger yet)
- ❌ Test coverage badge
- ❌ Release tags (`v0.1.0`, `v1.0.0`)

---

## 3. Known Bugs (discovered during the review)

These need to be fixed regardless of which phase we pick up next.

1. **`AssignAssetHandler` passes the wrong id to `Asset.AssignTo`** — `asset.AssignTo(asset.Id)` instead of `request.EmployeeId`. The parameter is currently ignored by the entity, so the bug is invisible to tests. **Fix:** change the entity signature to drop the parameter, then make the handler assert `assignment.EmployeeId == request.EmployeeId` in tests. ✅ **Fixed:** the handler calls `asset.AssignTo(request.EmployeeId)`, and `Asset.AssignTo` records the employee id on `AssignedToEmployeeId`.
2. **`Asset.SendToMaintenance()` allows an `Assigned` asset to be sent to maintenance** — should throw (the plan's "one-active-assignment rule" and audit-trail guarantee are violated otherwise). The unit test for this scenario is missing. ✅ **Fixed:** `Asset.SendToMaintenance()` throws `AssetNotAvailableException` for an assigned asset; the domain unit test covers it.
3. **`AssetStatus.Return` enum value is dead** — `Asset.Return()` sets status to `Available`. Decide: either remove `Return` from the enum (and the migration that introduced it) or document why it exists. Recommend removing. ✅ **Fixed:** the value was removed from the `AssetStatus` enum; `Asset.Return()` transitions to `Available`.
4. **`CreateAssetHandler` double-writes fields** — `Asset.Create` sets `name/vendorId/categoryId`, then `UpdateDetails` writes the same three plus optionals. Refactor so the factory takes all the fields once. ✅ **Fixed:** `Asset.Create` has a single overload that takes every field and populates it in one pass; `CreateAssetHandler` uses it.
5. **`GetDashboardSummaryHandler` field semantics undocumented** — `OpenIssues` counts both `Open` and `InProgress` issues (the SQL filter excludes only `Closed`/`Resolved`). Rename to `ActiveIssues` or document. ✅ **Fixed:** DTO field renamed to `ActiveIssues`; repo method renamed to `GetActiveCountAsync` (filter behaviour is unchanged: Open + InProgress). Tests updated.
6. **`GetIssuesHandler` pages in memory** — `MaxPageSize` clamp is meaningless if every issue is loaded then `.Skip().Take()` runs in-process. Push paging into `IAssetIssueRepository`. ✅ **Fixed:** added `GetFilteredPagedAsync(status, assetId, page, size)` and `GetFilteredCountAsync(status, assetId)` to `IAssetIssueRepository`; handler now calls both. The `Where + OrderBy + Skip + Take` shape is the one Cosmos EF translates to native offset/limit.

7. **Dead-code interface methods** — `IAssetRepository.GetPagedAsync`, `IAssetAssignmentRepository.GetActiveByEmployeeIdAsync`, the `GetByIdAsync` on lookup repositories. Either use them or remove them. ✅ **Fixed:** removed `IAssetRepository.GetPagedAsync` (replaced by `GetFilteredPagedAsync`) and `IAssetAssignmentRepository.GetActiveByEmployeeIdAsync` (no callers). The `GetByIdAsync` methods on `IVendorRepository` / `ICategoryRepository` / `IDepartmentRepository` / `IEmployeeRepository` are now used by the controllers and `EmployeeRepository` so they stay.
8. **`AssetAssignment.Return` uses `InvalidOperationException`** — every other domain transition throws a named domain exception. Add a `DomainException` base + `AssignmentAlreadyReturnedException`. ✅ **Fixed:** added `DomainException` abstract base; refactored the four existing domain exceptions to derive from it; added `AssignmentAlreadyReturnedException`; `AssetAssignment.Return` now throws it. The P0.2 middleware can map the whole `DomainException` hierarchy to 409 Conflict with one clause.
9. **`Employee.EmployeeID` (capital ID) C#-idiom violation** — rename to `Id` and let `EmployeeConfiguration` continue mapping the column. ✅ **Fixed:** renamed to `Id` across the entity, `EmployeeConfiguration`, `EmployeeRepository`, `FakeEmployeeRepository`, `CreateEmployeeHandler`, and all tests. The Cosmos document JSON now uses `"id"` (the C# name verbatim on the document provider). A real migration path would add a `JsonPropertyName("EmployeeID")` mapping, but for a portfolio app with no pre-existing data the clean rename wins.
10. **No `appsettings.json` default connection string** — first clone → first `dotnet run` → `InvalidOperationException`. ✅ **Fixed:** the Cosmos DB Emulator's well-known key is now committed to both `appsettings.json` and `appsettings.Development.json` so `dotnet run` works on a fresh clone. Production environments must override `ConnectionStrings__AssetFlowDb` via env var or Key Vault (out of scope — no production deploy).
11. **Role-scoped dashboard double-counts assets** — `GetDashboardSummaryHandler`'s scoped branch (Manager / Employee) reused one "distinct assets held" number for `TotalAssets`, `AvailableAssets` *and* `AssignedAssets`, so an employee holding one laptop saw "1 total / 1 available / 1 assigned" — claiming the same asset was simultaneously available and assigned. `AvailableAssets` was the outright lie: `Asset.AssignTo()` flips the status to `Assigned`. ✅ **Fixed:** added `IAssetRepository.GetCountByStatusForAssignedAssetsAsync(employeeIds)` (per-key `Count` + `Task.WhenAll` fan-out, no `GroupBy` — same Cosmos-safe pattern as `GetCountByStatusAsync`), and the scoped branch now reports each status from the resulting map. Scoped views legitimately show `AvailableAssets = 0`: unscoped inventory isn't attributable to a team, because a returned asset is back in the pool and no longer scoped. Two regression tests in `GetDashboardSummaryHandlerScopeTests` cover the self and team scopes.
12. **Angular dashboard requests reports the caller can't read** — the dashboard fired `/api/reports/assets-by-status`, `/api/reports/assignments-by-department` and `/api/reports/warranty-expiring` unconditionally, but `ReportsController` is gated by the `AdminOrAuditor` policy. An Employee or Manager therefore got three 403s on every visit, and — because each report's error handler swallowed the failure into an empty array — three "You don't have access to this resource." snackbars plus silently empty charts. ✅ **Fixed:** the dashboard now computes `canViewReports()` from `hasAnyRole(roles, ['Admin', 'Auditor'])` (mirroring `AuthorizationPolicies.AdminOrAuditor`) and only issues those three requests — and renders those widgets — when the caller is permitted. The four summary cards are unaffected: `/api/dashboard/summary` is open to any authenticated user and is role-scoped server-side. Five specs in `dashboard.component.spec.ts` cover the Admin / Auditor / Employee / Manager cases.
    > **Follow-up (not fixed):** the reports themselves remain org-wide-only. A role-scoped "assets by status" for a Manager is a product decision, not a bug fix — see the P5 backlog.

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

**Pass B complete (commits `4fc32f4` + `31a7bb8`):** the schema-shape items P2.1–P2.4 + Audit #4 are all closed against the Cosmos provider. Note: the "migration" verbiage in the original plan is stale — Cosmos has no migrations (the EF model snapshot is the schema doc — see P0.0.5). Schema changes land as `IEntityTypeConfiguration<T>` edits.

- ✅ P2.1 Add `MaintenanceType`, `IssuePriority`, `UserRole` enums — `UserRole` in P1.1; `IssuePriority`/`MaintenanceType` in B2/B3
- ✅ P2.2 Extend `Employee` with `DepartmentId` + `ManagerId` (self-ref), add `Department.ManagerId`, update `EmployeeConfiguration` (self-ref `Restrict`)
- ✅ P2.3 Extend `AssetIssue` with `Title`, `Priority`, `ReportedByEmployeeId` (Guid FK), `ResolvedByUserId` — commit `4fc32f4`
- ✅ P2.4 Extend `MaintenanceRecord` with `Type`, `Title`, `ScheduledDate`, `CompletedDate`, `Cost`, `LoggedByUserId`, `VendorId`, `Notes` + `InProgress` state — commit `31a7bb8`. Audit #4 closed (cancel forbidden from InProgress)
- ✅ P2.5 Add `IEmployeeRepository.GetDirectReportsAsync(managerId)` + handler (`GetTeamAssignmentsHandler`) — **closed in Pass C5** (`8b661c7`): `GetTeamAssignmentsHandler` is Manager-of-own-team OR Admin/Auditor; `GET /api/assignments/team/{managerId:guid}` ships with 6 authorization tests
- ✅ P2.6 Remove `AssetStatus.Return` enum value — **plan audit found no such enum value existed.** `AssetStatus` has always been `Available / Assigned / UnderMaintenance / Retired / Disposed`. The `asset.Return()` method referenced by `ReturnAssetHandler` is a domain method on `Asset`, not an enum value. Plan item closed with no code change.
- ✅ P2.7 Rename `Employee.EmployeeID` → `Employee.Id` — already named `Id` at the C# level
- ✅ P2.8 Replace `InvalidOperationException` in `AssetAssignment.Return` with a domain exception — **plan audit found the return path is already clean.** `AssetAssignment.Return` throws `AssignmentAlreadyReturnedException` (P0.1 base class); `Asset.Return()` throws `InvalidStatusTransitionException`; `ReturnAssetHandler` throws `AssetNotAvailableException` when there is no active assignment. No raw `InvalidOperationException` in the return path. Plan item closed with no code change.
- ✅ P2.9 Seed reference data (`SeedDataHostedService`) — categories, vendors, departments, 4 employees, 5 assets, 1 assignment seeded on first Dev/Testing boot (P0.0.6). User seed intentionally skipped (P1.1).

**Done when:** plan's "Domain Model" table matches the C# entities field-for-field (now true for P2.1–P2.9 — P2.5 closed at Pass C5, `8b661c7`), and `dotnet test` is green (**417/4/0 passing**).

### P3 — Reporting endpoints (Phase 4 close-out) ✅ **Pass C complete**
- ✅ P3.1 `ReportsController`: `GET /api/reports/assets-by-status`, `GET /api/reports/assignments-by-department`, `GET /api/reports/warranty-expiring?withinDays=30` — committed `ceb8214`, `4fb9d7b`, `9b90135`
- ✅ P3.2 `DashboardController`: role-scoped `GET /api/dashboard/summary` (`all`/`team`/`self`/`unknown`) — committed `a3e0686`
- ✅ P3.3 Paging for `GetIssuesHandler` (push `Skip/Take` into `IAssetIssueRepository`) — audited in Pass C6; was already in place via `GetFilteredPagedAsync` + `GetFilteredCountAsync`. Pass D follow-up: ORDER BY moved in-memory (SQLite can't translate `DateTimeOffset` in ORDER BY; same pattern as `AssetAssignmentRepository.GetActiveByEmployeeIdsAsync`)
- ✅ P3.4 Integration tests for every controller action — 23 controller integration tests added in Pass C7 (Reports × 7, Dashboard × 6, Assignments × 10). 200/401/403 paths covered per role.

### P3 close-out — audit log + IssuesController (Pass D)
- ✅ P3.5 `AuditLog` entity + `SaveChangesAsync` override — every Added/Modified/Removed writes one append-only row in the same transaction. Change-tracker stamps the timestamp; callers can't lie. `AuditAction` enum, `AuditLogConfiguration` (partition by `EntityName`), 8 unit tests in `AuditLogTests`. Committed `2369a4a`.
- ✅ P3.6 `IssuesController` (`GET /api/issues`, `POST /api/issues`, `POST /api/issues/{id}/status`) + latent `AssetIssueRepository` ORDER BY fix. Committed `a8b5070`.
- ✅ P3.7 Wire-format hardening — `JsonStringEnumConverter` registered globally; `LoginResultDto.Roles` is now `IReadOnlyCollection<string>`; test client uses `TestJson.ReadJsonAsync`. Committed `6b97abf`. Angular client can now send `"High"` / `"Assigned"` / `"Admin"` instead of integer ordinals.

### P2.5 — Manager-of-own-team auth (Pass C5)
- ✅ P2.5 Loosened `GetTeamAssignmentsHandler` from Admin-only to "Manager-of-own-team OR Admin/Auditor". Employee → 403. New `AssignmentsController` with `GET /team/{managerId:guid}` — committed `8b661c7`. 6 new authorization tests + the existing 3 data-shape tests.

### P4 — Angular foundation (Phase 5 first half)
- ✅ P4.1 `core/` services: `AuthService`, `ApiService`, `JwtInterceptor`, `ErrorInterceptor`, `AuthGuard`, `RoleGuard`
- ✅ P4.2 App shell: `mat-toolbar` + `mat-sidenav` with role-filtered nav
- ✅ P4.3 `features/auth/login` (Jest spec-first, then implementation)
- ✅ P4.4 `features/dashboard`: 4 summary cards + Chart.js doughnut + bar chart + warranty-expiring table
- 🟡 P4.5 `features/assets`: list + detail landed; create/edit + assign/return dialogs still to do
- ❌ P4.6 NgRx `auth` and `assets` feature stores (actions / reducer / selectors / effects, each spec-first) — `provideStore()` is registered but the root slice is empty; state lives in component signals
- ✅ P4.7 `data-testid` convention enforced in every template

**Done when:** the Angular app logs in, lists assets, opens an asset detail, and can complete the assign→return flow against the live API.

**Status (2026-11-07):** P4.1–P4.4 + P4.7 are implemented and green (`npm run build` clean, 33/33 Jest specs). P4.5 is half done and P4.6 is deferred to P5 — the remaining P4 gap is the asset write-path dialogs.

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
  > ✅ The architecture *document set* is complete — `docs/architecture/` has 9 written documents and 33 Mermaid diagrams. What remains is the README-level copy: an inline diagram, the quick-start, and the badges.
- P7.2 Portfolio hygiene: pinned repo, profile README, `v1.0.0` tag

---

## 5. Effort Estimate (rough)

| Bucket | Days (20+ hrs/wk) | Notes |
|---|---|---|
| **P0.0 — Cosmos pivot** | ✅ done | All 10 items complete (P0.0.6 SeedData in `8571f93`; P0.0.7 GroupBy rewrite in this commit) |
| P0 — API trunk | ✅ done | All 8 items complete; 4 controller integration tests green |
| P1 — Auth + RBAC | ✅ done | P1.1–P1.6 across 5 commits (`8e5bf43`, `f7837ba`, `c8ea85d`, `98e9c89`, `c0deca0`) |
| P2 — Data-model reconciliation | ✅ done | Pass B (P2.1–P2.4) + Pass C5 (P2.5 manager-of-own-team) |
| P3 — Reporting + audit + IssuesController + wire | ✅ done | Pass C1–C7 + Pass D P3.5–P3.7 + P3.7 CORS/seed/write-endpoints. 62 controller integration tests total |
| P4 — Angular foundation | ✅ done | Auth, shell, dashboard, assets list + detail. Remaining: asset write-path dialogs, NgRx feature stores |
| P5 — Angular completion | 3 | Remaining features + shared components + coverage |
| P6 — CI/CD (manual triggers, build-only CD, no deploy) | 0.5 | `workflow_dispatch` for both; documented in README |
| P7 — Polish | 0.5 | |
| **Total remaining** | **~2.5 days** | Backend complete (P0–P3 all green, **417/4/0 tests**). The remaining work is Angular (P5 completion + the last P4 dialogs), CI/CD (P6), and polish (P7). |

---

## 6. How to update this document

1. After every PR, find the matching line in the Phase-by-Phase table and tick / untick it. If the PR introduces a new task not listed, add it under the appropriate Phase with the same ✅/🟡/❌ markers.
2. If a bug is discovered that affects a future priority, add it to Section 3 and reference its number from Section 4 (e.g. "Fix bugs #1–#4 as part of P0.7").
3. Every Friday, re-rank Section 4 if priorities shifted, and re-estimate Section 5.
4. Keep this file in the same commit as the code change it describes whenever practical — the status doc should never lie about the code that's in `main`.
5. **Workflow trigger rule:** CI and CD run **only** on manual `workflow_dispatch`. Before merging any PR, manually trigger CI on the PR branch (Actions → CI → Run workflow → ref = PR branch). Before any production deploy, manually trigger CD with `environment=production` and `ref=main`. Log successful runs in `docs/RUNLOG.md` (a new file) with date, ref, and outcome.

Last reviewed against: Pass C (C1–C8) on `main` (HEAD as of this session).
