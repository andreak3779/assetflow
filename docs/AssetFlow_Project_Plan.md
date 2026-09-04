# AssetFlow — IT Asset & Equipment Tracker
## Portfolio Project Plan · Senior Full-Stack .NET Developer

---

## App Concept

**AssetFlow** is a multi-role IT asset management platform where IT Admins register and assign equipment, Managers oversee their team's assets, Employees view what they hold and submit issues, and Auditors have read-only visibility across the entire inventory.


---

## Domain Model

### Entities & Fields

#### Asset
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| AssetTag | AssetTag (VO) | Unique — format `AST-00001` |
| Name | string | e.g. "Dell Latitude 5540" |
| Description | string? | |
| CategoryId | Guid (FK) | → Category |
| VendorId | Guid? (FK) | → Vendor (nullable) |
| SerialNumber | string? | |
| PurchaseDate | DateOnly? | |
| PurchaseCost | decimal? | |
| WarrantyExpiry | DateOnly? | |
| Status | AssetStatus (enum) | Available / Assigned / UnderMaintenance / Retired / Disposed |
| LocationId | Guid? (FK) | → Location (optional stretch) |
| Notes | string? | |

#### Category
| Field | Type |
|---|---|
| Id | Guid |
| Name | string (e.g. Laptop, Monitor, Server) |
| Description | string? |
| IsActive | bool |

#### Vendor
| Field | Type |
|---|---|
| Id | Guid |
| Name | string |
| ContactEmail | string? |
| ContactPhone | string? |
| Website | string? |
| Address | string? |
| Notes | string? |
| IsActive | bool |

#### Employee
| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| EmployeeNumber | EmployeeNumber (VO) | Format `EMP-XXXX` |
| FirstName | string | |
| LastName | string | |
| Email | string | |
| DepartmentId | Guid (FK) | → Department |
| ManagerId | Guid? (FK) | → Employee (self-referencing) |
| IsActive | bool | |

#### Department
| Field | Type |
|---|---|
| Id | Guid |
| Name | string |
| ManagerId | Guid (FK → Employee) |

#### AssetAssignment *(the audit trail entity — append-only)*
| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| AssetId | Guid (FK) | |
| EmployeeId | Guid (FK) | |
| AssignedByUserId | string (FK) | → ApplicationUser |
| AssignedAt | DateTimeOffset | |
| ReturnedAt | DateTimeOffset? | null = currently active |
| ReturnedByUserId | string? (FK) | → ApplicationUser |
| Notes | string? | |

> **Key rule:** never delete assignment rows. `ReturnedAt = null` means active. This gives you the full audit trail for free.

#### MaintenanceRecord
| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| AssetId | Guid (FK) | |
| VendorId | Guid? (FK) | |
| Title | string | |
| Description | string | |
| Type | MaintenanceType (enum) | Repair / Upgrade / Inspection / Replacement |
| Status | MaintenanceStatus (enum) | Scheduled / InProgress / Completed / Cancelled |
| ScheduledDate | DateOnly | |
| CompletedDate | DateOnly? | |
| Cost | decimal? | |
| LoggedByUserId | string (FK) | → ApplicationUser |
| Notes | string? | |

#### AssetIssue *(submitted by Employee)*
| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| AssetId | Guid (FK) | |
| ReportedByEmployeeId | Guid (FK) | |
| Title | string | |
| Description | string | |
| Priority | IssuePriority (enum) | Low / Medium / High / Critical |
| Status | AssetIssueStatus (enum) | Open / InProgress / Resolved / Closed |
| ResolvedByUserId | string? | |
| ResolvedAt | DateTimeOffset? | |
| Resolution | string? | |
| CreatedAt | DateTimeOffset | |

#### ApplicationUser *(extends IdentityUser)*
| Field | Type |
|---|---|
| EmployeeId | Guid? (FK → Employee) |
| RefreshToken | string? |
| RefreshTokenExpiry | DateTime? |

---

### Status Workflows

**Asset Status Transitions**
```
Available ──[Assign]──────────────► Assigned
Assigned  ──[Return]──────────────► Available
Available/Assigned ─[Send to Maint]► UnderMaintenance
UnderMaintenance ──[Complete]──────► Available
Available ──[Retire]──────────────► Retired
Retired ────[Dispose]─────────────► Disposed
```

**Issue Status Transitions**
```
[Employee submits]  → Open
[IT Admin/Manager]  → InProgress
[IT Admin/Manager]  → Resolved
[Auto/Manual close] → Closed
```

---

### Business Rules

- An asset can have only **one active assignment** at a time (`ReturnedAt IS NULL`)
- An asset must be **Available** before it can be assigned
- An asset must be **returned** before it can be reassigned to someone else
- An asset **cannot be retired** while it has an active assignment
- Maintenance sets asset status to **UnderMaintenance** automatically
- A Manager can only view assets assigned to their **direct reports**
- An Auditor has **read-only** access — zero write operations permitted
- Assignment rows are **immutable** — no deletes, only `ReturnedAt` updates

---

## Solution Architecture

### Folder Structure

```
AssetFlow/
├── src/
│   ├── AssetFlow.Domain/               ← zero external dependencies
│   │   ├── Entities/
│   │   │   ├── Asset.cs
│   │   │   ├── AssetAssignment.cs
│   │   │   ├── AssetIssue.cs
│   │   │   ├── Category.cs
│   │   │   ├── Department.cs
│   │   │   ├── Employee.cs
│   │   │   ├── MaintenanceRecord.cs
│   │   │   └── Vendor.cs
│   │   ├── Enums/
│   │   │   ├── AssetStatus.cs
│   │   │   ├── IssuePriority.cs
│   │   │   ├── IssueStatus.cs
│   │   │   ├── MaintenanceStatus.cs
│   │   │   ├── MaintenanceType.cs
│   │   │   └── UserRole.cs
│   │   ├── Exceptions/
│   │   │   ├── AssetAlreadyAssignedException.cs
│   │   │   ├── AssetNotAvailableException.cs
│   │   │   ├── DomainException.cs
│   │   │   ├── InvalidStatusTransitionException.cs
│   │   │   └── UnauthorisedOperationException.cs
│   │   ├── ValueObjects/
│   │   │   ├── AssetTag.cs             ← record, validates AST-XXXXX format
│   │   │   └── EmployeeNumber.cs       ← record, validates EMP-XXXX format
│   │   └── Interfaces/
│   │       └── Repositories/
│   │           ├── IAssetRepository.cs
│   │           ├── IAssetAssignmentRepository.cs
│   │           ├── IAssetIssueRepository.cs
│   │           ├── ICategoryRepository.cs
│   │           ├── IDepartmentRepository.cs
│   │           ├── IEmployeeRepository.cs
│   │           ├── IMaintenanceRecordRepository.cs
│   │           ├── IUnitOfWork.cs
│   │           └── IVendorRepository.cs
│   │
│   ├── AssetFlow.Application/          ← depends on Domain only
│   │   ├── DTOs/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   ├── Handlers/
│   │   └── Validators/
│   │
│   ├── AssetFlow.Infrastructure/       ← depends on Application + Domain
│   │   ├── Data/
│   │   │   ├── AssetFlowDbContext.cs
│   │   │   ├── Configurations/         ← one file per entity, Fluent API only
│   │   │   └── Migrations/
│   │   ├── Identity/
│   │   │   └── ApplicationUser.cs
│   │   └── Repositories/               ← EF Core implementations
│   │
│   └── AssetFlow.API/                  ← depends on Infrastructure
│       ├── Controllers/
│       ├── Middleware/
│       ├── Extensions/                 ← DI registration helpers
│       └── Program.cs
│
├── tests/
│   └── AssetFlow.Tests/
│       └── Unit/
│           ├── Domain/                 ← entity + value object tests
│           ├── Application/            ← handler tests (Moq)
│           └── API/                    ← controller tests (Moq)
│
├── assetflow-ui/                       ← Angular project
│   └── src/app/
│       ├── core/                       ← singleton services, interceptors, guards
│       ├── shared/                     ← reusable UI components, pipes
│       ├── store/                      ← NgRx feature stores
│       └── features/
│           ├── auth/
│           ├── dashboard/
│           ├── assets/
│           ├── assignments/
│           ├── maintenance/
│           ├── vendors/
│           ├── employees/
│           └── issues/
│
├── .github/
│   └── workflows/
│       ├── ci.yml                      ← build + test on PRs
│       └── cd.yml                      ← deploy to Azure on push to main
│
├── docs/
│   └── architecture.png
│
└── README.md
```

---

## API Endpoints

| Method | Route | Role | Description |
|---|---|---|---|
| POST | `/api/auth/login` | Public | JWT + refresh token |
| POST | `/api/auth/refresh` | Public | Rotate refresh token |
| GET | `/api/assets` | All | List assets (Manager: team-scoped) |
| GET | `/api/assets/{id}` | All | Asset detail |
| POST | `/api/assets` | Admin | Create asset |
| PUT | `/api/assets/{id}` | Admin | Update asset |
| DELETE | `/api/assets/{id}` | Admin | Retire/dispose asset |
| POST | `/api/assets/{id}/assign` | Admin | Assign asset to employee |
| POST | `/api/assets/{id}/return` | Admin | Return asset |
| GET | `/api/assets/{id}/history` | Admin, Auditor | Full assignment history |
| GET | `/api/assignments` | Admin, Auditor | All active assignments |
| GET | `/api/assignments/my` | Authenticated | Own current assignments (caller's Employee row) |
| GET | `/api/assignments/team/{managerId}` | Manager (own team), Admin, Auditor | Team assignments |
| GET | `/api/maintenance` | Admin, Auditor | All maintenance records |
| POST | `/api/maintenance` | Admin | Log maintenance record |
| PUT | `/api/maintenance/{id}` | Admin | Update maintenance |
| GET | `/api/issues` | Admin, Manager | All/team issues |
| POST | `/api/issues` | Employee | Submit issue |
| PUT | `/api/issues/{id}/status` | Admin, Manager | Update issue status |
| GET | `/api/vendors` | Admin, Auditor | All vendors |
| POST | `/api/vendors` | Admin | Create vendor |
| PUT | `/api/vendors/{id}` | Admin | Update vendor |
| GET | `/api/categories` | All | All categories |
| POST | `/api/categories` | Admin | Create category |
| GET | `/api/employees` | Admin, Manager | Employee list |
| POST | `/api/employees` | Admin | Create employee |
| GET | `/api/dashboard/summary` | All | Role-scoped summary stats |
| GET | `/api/reports/assets-by-status` | Admin, Auditor | Status breakdown |
| GET | `/api/reports/assignments-by-department` | Admin, Auditor | By dept |
| GET | `/api/reports/warranty-expiring` | Admin, Auditor | Upcoming expirations |

> **Role-mapping clarification (Pass B audit #2/#3):** the "Role" column lists the *intended business role*. ASP.NET Core authorization policies are coarser than the role list — the implementation uses the policies `AdminOnly`, `ManagerOrAbove`, `Authenticated`, and `AdminOrAuditor` (see P1.3 in `docs/AssetFlow_STATUS.md`). Specifically:
> - `POST /api/assets/{id}/assign` and `POST /api/assets/{id}/return` are guarded by `ManagerOrAbove`, not `Admin` only — managers can also rebalance their team's equipment.
> - Read endpoints (`/api/vendors`, `/api/categories`, `/api/employees`, `/api/dashboard/summary`) are guarded by `Authenticated` rather than `Admin, Auditor` only — every signed-in user can read the lookups; role-scoped filtering happens inside the handler.

---

## Angular Store Architecture (NgRx)

```
store/
├── auth/
│   ├── auth.state.ts       { user, token, role, loading, error }
│   ├── auth.actions.ts
│   ├── auth.effects.ts     ← login, logout, token refresh
│   └── auth.selectors.ts
│
├── assets/
│   ├── asset.state.ts      { assets[], selected, loading, filters, pagination }
│   ├── asset.actions.ts
│   ├── asset.effects.ts    ← CRUD, assign, return
│   └── asset.selectors.ts
│
├── assignments/
│   ├── assignment.state.ts { active[], history[], myAssignments[], loading }
│   ├── assignment.actions.ts
│   ├── assignment.effects.ts
│   └── assignment.selectors.ts
│
├── maintenance/
│   ├── maintenance.state.ts
│   ├── maintenance.actions.ts
│   ├── maintenance.effects.ts
│   └── maintenance.selectors.ts
│
├── vendors/
│   └── ...
│
└── dashboard/
    ├── dashboard.state.ts  { summary, assetsByStatus, recentActivity }
    ├── dashboard.actions.ts
    ├── dashboard.effects.ts
    └── dashboard.selectors.ts
```

---

## Phase Plan

### Timeline Overview

| Phase | Name | Est. Days at 20+ hrs/wk |
|---|---|---|
| 0 | Foundation & Setup | 2 |
| 1 | Domain Layer | 3 |
| 2 | Application Layer | 3 |
| 3 | Infrastructure Layer | 4 |
| 4 | API Layer | 3 |
| 5 | Angular Frontend | 8 |
| 6 | Unit Tests | 2 |
| 7 | CI/CD Pipeline | 1 |
| 8 | README & Polish | 1 |
| **Total** | | **~27 days (~4 weeks)** |

---

### ✅ Phase 0 — Foundation & Setup (2 days)

**GitHub**
- [ ] Create public repo: `assetflow` (MIT license, .gitignore: Visual Studio)
- [ ] Add placeholder README with app name and "In Development" badge
- [ ] Set branch strategy: `main` (protected, PR required), `develop`, `feature/phase-N-*`
- [ ] Add issue labels: `phase-0` through `phase-8`, `bug`, `docs`, `enhancement`

**Solution Setup**
```bash
dotnet new sln -n AssetFlow
dotnet new classlib -n AssetFlow.Domain        -o src/AssetFlow.Domain
dotnet new classlib -n AssetFlow.Application   -o src/AssetFlow.Application
dotnet new classlib -n AssetFlow.Infrastructure -o src/AssetFlow.Infrastructure
dotnet new webapi   -n AssetFlow.API           -o src/AssetFlow.API
dotnet new xunit    -n AssetFlow.Tests         -o tests/AssetFlow.Tests

dotnet sln add src/AssetFlow.Domain src/AssetFlow.Application \
               src/AssetFlow.Infrastructure src/AssetFlow.API \
               tests/AssetFlow.Tests

# Enforce Clean Architecture dependency direction
dotnet add src/AssetFlow.Application   reference src/AssetFlow.Domain
dotnet add src/AssetFlow.Infrastructure reference src/AssetFlow.Application
dotnet add src/AssetFlow.API           reference src/AssetFlow.Infrastructure
dotnet add tests/AssetFlow.Tests       reference src/AssetFlow.Application
```

**Angular Setup**
```bash
ng new assetflow-ui --routing --style=scss --standalone
cd assetflow-ui
ng add @ngrx/store @ngrx/effects @ngrx/entity @ngrx/store-devtools
npm install @angular/material @angular/cdk
npm install chart.js ng2-charts   # dashboard charts
```

**Azure Resources (Portal or CLI)**
- [ ] Resource Group: `rg-assetflow-prod`
- [ ] App Service Plan: `asp-assetflow` (F1 Free tier)
- [ ] App Service: `assetflow-api` (.NET 8, Windows)
- [ ] SQL Server: `sql-assetflow` + Database: `assetflow-db` (Basic ~$5/mo)
- [ ] Key Vault: `kv-assetflow` (store connection string + JWT key)

**Add to `.gitignore`**
- [ ] `**/appsettings.Development.json` — never commit local secrets

---

### ✅ Phase 1 — Domain Layer (3 days)

**Goal:** Pure C# business vocabulary. Zero EF Core. Zero HTTP. Zero NuGet dependencies.

**Enums** (`AssetFlow.Domain/Enums/`)
- [ ] `AssetStatus.cs` — Available, Assigned, UnderMaintenance, Retired, Disposed
- [ ] `MaintenanceType.cs` — Repair, Upgrade, Inspection, Replacement
- [ ] `MaintenanceStatus.cs` — Scheduled, InProgress, Completed, Cancelled
- [ ] `IssuePriority.cs` — Low, Medium, High, Critical
- [x] `AssetIssueStatus.cs` — Open, InProgress, Resolved, Closed *(renamed from `IssueStatus` per Pass B audit #1; matches the `Asset`/`Maintenance` family naming convention)*
- [ ] `UserRole.cs` — Admin, Manager, Employee, Auditor

**Value Objects** (`AssetFlow.Domain/ValueObjects/`)
- [ ] `AssetTag.cs` — `record AssetTag(string Value)` with regex validation (`AST-\d{5}`)
- [ ] `EmployeeNumber.cs` — `record EmployeeNumber(string Value)` with validation (`EMP-\d{4}`)

**Exceptions** (`AssetFlow.Domain/Exceptions/`)
- [ ] `DomainException.cs` — base class
- [ ] `AssetAlreadyAssignedException.cs`
- [ ] `AssetNotAvailableException.cs`
- [ ] `InvalidStatusTransitionException.cs`
- [ ] `UnauthorisedOperationException.cs`
- [ ] `AssetCurrentlyAssignedException.cs` — thrown when trying to retire an assigned asset

**Entities** (`AssetFlow.Domain/Entities/`)

- [ ] `Category.cs` — simple, no domain methods needed
- [ ] `Vendor.cs` — simple, no domain methods needed
- [ ] `Department.cs` — simple
- [ ] `Employee.cs`
  - Factory method: `Employee.Create(employeeNumber, firstName, lastName, email, departmentId)`
  - Method: `Deactivate()` — sets IsActive = false; throws if has active assignments
- [ ] `Asset.cs` ← **most important entity**
  - Factory method: `Asset.Create(name, categoryId, assetTag, ...)`
  - Method: `AssignTo(Guid employeeId)` — validates Status == Available, sets Status = Assigned
  - Method: `Return()` — validates Status == Assigned, sets Status = Available
  - Method: `SendToMaintenance()` — sets Status = UnderMaintenance
  - Method: `CompleteMainteance()` — sets Status = Available
  - Method: `Retire()` — validates Status == Available (not Assigned), sets Status = Retired
  - Method: `Dispose()` — validates Status == Retired, sets Status = Disposed
- [ ] `AssetAssignment.cs`
  - Factory method: `AssetAssignment.Create(assetId, employeeId, assignedByUserId, notes)`
  - Method: `Close(returnedByUserId)` — sets ReturnedAt = now
  - Property: `IsActive` — ReturnedAt == null
- [ ] `MaintenanceRecord.cs`
  - Factory method: `MaintenanceRecord.Create(...)`
  - Method: `Complete(completedDate, cost)` — sets Status = Completed
  - Method: `Cancel()` — sets Status = Cancelled
- [ ] `AssetIssue.cs`
  - Factory method: `AssetIssue.Create(assetId, reportedByEmployeeId, title, description, priority)`
  - Method: `StartProgress(resolvedByUserId)` — sets Status = InProgress
  - Method: `Resolve(resolution, resolvedByUserId)` — sets Status = Resolved, records resolution
  - Method: `Close()` — sets Status = Closed

**Repository Interfaces** (`AssetFlow.Domain/Interfaces/Repositories/`)
- [ ] `IAssetRepository.cs`
  ```csharp
  Task<Asset?> GetByIdAsync(Guid id, CancellationToken ct = default);
  Task<Asset?> GetByTagAsync(AssetTag tag, CancellationToken ct = default);
  Task<IEnumerable<Asset>> GetAllAsync(AssetStatus? status = null, Guid? categoryId = null, CancellationToken ct = default);
  Task<bool> HasActiveAssignmentAsync(Guid assetId, CancellationToken ct = default);
  Task AddAsync(Asset asset, CancellationToken ct = default);
  Task UpdateAsync(Asset asset, CancellationToken ct = default);
  ```
- [ ] `IAssetAssignmentRepository.cs`
  ```csharp
  Task<AssetAssignment?> GetActiveByAssetIdAsync(Guid assetId, CancellationToken ct = default);
  Task<IEnumerable<AssetAssignment>> GetByAssetIdAsync(Guid assetId, CancellationToken ct = default);
  Task<IEnumerable<AssetAssignment>> GetActiveByEmployeeIdAsync(Guid employeeId, CancellationToken ct = default);
  Task<IEnumerable<AssetAssignment>> GetActiveByDepartmentIdAsync(Guid departmentId, CancellationToken ct = default);
  Task AddAsync(AssetAssignment assignment, CancellationToken ct = default);
  Task UpdateAsync(AssetAssignment assignment, CancellationToken ct = default);
  ```
- [ ] `IEmployeeRepository.cs`, `IVendorRepository.cs`, `ICategoryRepository.cs`
- [ ] `IMaintenanceRecordRepository.cs`, `IAssetIssueRepository.cs`
- [ ] `IUnitOfWork.cs` — exposes all repositories + `SaveChangesAsync`

---

### ✅ Phase 2 — Application Layer (3 days)

**Goal:** Define use cases as commands and queries. No EF Core. No HTTP.

**NuGet Packages**
```bash
cd src/AssetFlow.Application
dotnet add package MediatR
dotnet add package FluentValidation
dotnet add package FluentValidation.DependencyInjectionExtensions
```

**DTOs** (`AssetFlow.Application/DTOs/`)
- [ ] `AssetDto.cs` — Id, AssetTag, Name, Category, Vendor, Status, CurrentAssignee
- [ ] `AssetDetailDto.cs` — all fields + active assignment + last 5 history rows
- [ ] `AssetAssignmentDto.cs` — Id, AssetTag, AssetName, EmployeeName, AssignedAt, ReturnedAt
- [ ] `AssignAssetDto.cs` (request) — EmployeeId, Notes
- [ ] `MaintenanceRecordDto.cs`
- [ ] `CreateMaintenanceRecordDto.cs` (request)
- [ ] `AssetIssueDto.cs`
- [ ] `CreateAssetIssueDto.cs` (request)
- [x] `VendorDto.cs`, `CreateVendorDto.cs`, `UpdateVendorDto.cs`
- [ ] `DashboardSummaryDto.cs` — TotalAssets, AssignedCount, AvailableCount, UnderMaintenanceCount, OpenIssuesCount, WarrantyExpiringCount
- [ ] `PagedResultDto<T>.cs` — Items, TotalCount, Page, PageSize

**Commands** (`AssetFlow.Application/Commands/`)
- [ ] `CreateAssetCommand` → returns `Guid`
- [ ] `UpdateAssetCommand` → returns `bool`
- [ ] `AssignAssetCommand` → returns `Guid` (AssignmentId)
- [ ] `ReturnAssetCommand` → returns `bool`
- [ ] `CreateMaintenanceRecordCommand` → returns `Guid`
- [ ] `CompleteMaintenanceCommand` → returns `bool`
- [ ] `CreateAssetIssueCommand` → returns `Guid`
- [ ] `UpdateIssueStatusCommand` → returns `bool`
- [ ] `CreateVendorCommand` → returns `Guid`
- [x] `UpdateVendorCommand` → returns `bool`
- [ ] `CreateEmployeeCommand` → returns `Guid`

**Queries** (`AssetFlow.Application/Queries/`)
- [ ] `GetAssetByIdQuery` → `AssetDetailDto`
- [ ] `GetAssetsQuery` (with filters: status, category, page) → `PagedResultDto<AssetDto>`
- [ ] `GetMyAssignmentsQuery` → `IEnumerable<AssetAssignmentDto>`
- [ ] `GetTeamAssignmentsQuery` (Manager) → `IEnumerable<AssetAssignmentDto>`
- [ ] `GetAllAssignmentsQuery` (Admin/Auditor) → `PagedResultDto<AssetAssignmentDto>`
- [ ] `GetAssetHistoryQuery` → `IEnumerable<AssetAssignmentDto>`
- [ ] `GetMaintenanceRecordsQuery` → `PagedResultDto<MaintenanceRecordDto>`
- [ ] `GetAssetIssuesQuery` → `PagedResultDto<AssetIssueDto>`
- [ ] `GetDashboardSummaryQuery` → `DashboardSummaryDto`
- [ ] `GetWarrantyExpiringQuery` → `IEnumerable<AssetDto>`

**Handlers** — one handler class per command/query. Keep thin: validate → call domain → persist → return DTO.

**Validators** (`AssetFlow.Application/Validators/`)
- [ ] `CreateAssetValidator` — Name required, CategoryId valid, AssetTag format
- [ ] `AssignAssetValidator` — EmployeeId required
- [ ] `CreateMaintenanceRecordValidator` — ScheduledDate not in past, Title required
- [ ] `CreateAssetIssueValidator` — Title + Description required

---

### ✅ Phase 3 — Infrastructure Layer (4 days)

**Goal:** Data access and authentication plumbing.

**NuGet Packages**
```bash
cd src/AssetFlow.Infrastructure
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add package Microsoft.IdentityModel.Tokens
dotnet add package System.IdentityModel.Tokens.Jwt
```

**Identity**
- [ ] `ApplicationUser.cs` — extends `IdentityUser`, adds `EmployeeId` + refresh token fields

**DbContext**
- [ ] `AssetFlowDbContext.cs` — extends `IdentityDbContext<ApplicationUser>`
  - DbSets for all entities
  - `OnModelCreating` calls `builder.ApplyConfigurationsFromAssembly(...)`
  - Override `SaveChangesAsync` to write to AuditLog automatically

**Entity Configurations** (`Data/Configurations/`) — one file per entity, Fluent API only, no data annotations
- [ ] `AssetConfiguration.cs`
  - OwnsOne for AssetTag value object
  - HasOne(Category) with DeleteBehavior.Restrict
  - HasOne(Vendor) with DeleteBehavior.SetNull
  - Property constraints (Name max 200, SerialNumber max 100)
- [ ] `AssetAssignmentConfiguration.cs`
  - HasOne(Asset) with DeleteBehavior.Restrict
  - HasOne(Employee) with DeleteBehavior.Restrict
  - Index on (AssetId, ReturnedAt) for active assignment lookups
- [ ] `EmployeeConfiguration.cs`
  - OwnsOne for EmployeeNumber value object
  - HasOne(Manager).WithMany(DirectReports) self-reference with DeleteBehavior.Restrict
- [ ] `MaintenanceRecordConfiguration.cs`, `AssetIssueConfiguration.cs`
- [ ] `VendorConfiguration.cs`, `CategoryConfiguration.cs`, `DepartmentConfiguration.cs`

**Migrations**
```bash
# Run from solution root
dotnet ef migrations add InitialCreate --project src/AssetFlow.Infrastructure --startup-project src/AssetFlow.API
dotnet ef migrations add SeedReferenceData --project src/AssetFlow.Infrastructure --startup-project src/AssetFlow.API
dotnet ef database update --project src/AssetFlow.Infrastructure --startup-project src/AssetFlow.API
```

**Seed Data** (in `SeedReferenceData` migration or `HasData`)
- [ ] 4 Categories: Laptop, Desktop, Monitor, Peripheral
- [ ] 2 Vendors: Dell Canada, HP Canada
- [ ] 2 Departments: IT, Operations
- [ ] 4 ApplicationUsers (one per role) with seeded passwords
- [ ] 4 Employees linked to those users
- [ ] 5 sample Assets in various statuses
- [ ] 2 active AssetAssignments

**Repository Implementations** (`Repositories/`)
- [ ] `AssetRepository.cs` — implement interface, include index-optimised queries
- [ ] `AssetAssignmentRepository.cs` — active assignment lookup via `ReturnedAt IS NULL`
- [ ] `EmployeeRepository.cs`
- [ ] `VendorRepository.cs`, `CategoryRepository.cs`
- [ ] `MaintenanceRecordRepository.cs`, `AssetIssueRepository.cs`
- [ ] `UnitOfWork.cs` — wraps all repositories

**JWT Service**
- [ ] `JwtService.cs` implements `IJwtService`
  - `GenerateAccessToken(ApplicationUser user, IList<string> roles)` → short-lived JWT (15 min)
  - `GenerateRefreshToken()` → cryptographically random string
  - `ValidateToken(string token)` → `ClaimsPrincipal?`

---

### ✅ Phase 4 — API Layer (3 days)

**Goal:** Thin HTTP entry points. Controllers dispatch to MediatR and return appropriate status codes.

**NuGet Packages**
```bash
cd src/AssetFlow.API
dotnet add package MediatR
dotnet add package Swashbuckle.AspNetCore
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

**Program.cs** — configure in this order:
1. DbContext + Identity
2. MediatR + FluentValidation
3. JWT Bearer authentication
4. Authorization policies (`RequireRole("Admin")`, `"Manager"`, etc.)
5. Swagger/OpenAPI with JWT support in UI
6. CORS (allow `http://localhost:4200` + production Angular URL)
7. Map controllers
8. Global exception handling middleware

**Controllers**
- [ ] `AuthController` — `POST /api/auth/login`, `POST /api/auth/refresh`
- [ ] `AssetsController` — CRUD + assign + return + history
- [ ] `AssignmentsController` — `GET` with role-scoped variants (`/my`, `/team`, `/all`)
- [x] `MaintenanceController` — POST + PUT for maintenance records (Admin only; P2 close-out)
- [ ] `IssuesController` — submit + status updates
- [x] `VendorsController` — GET (authed) + POST/PUT (Admin); P2 close-out added the writes
- [ ] `CategoriesController` — `GET` all (public to authed users), `POST`/`PUT` Admin only
- [ ] `EmployeesController` — Admin/Manager reads; Admin writes
- [ ] `DashboardController` — role-scoped summary
- [ ] `ReportsController` — assets-by-status, assignments-by-dept, warranty-expiring

**Global Exception Middleware**
```csharp
// Middleware/ExceptionMiddleware.cs
catch (DomainException ex)         → 422 Unprocessable Entity
catch (ValidationException ex)     → 400 Bad Request (with field errors)
catch (UnauthorizedAccessException) → 403 Forbidden
catch (KeyNotFoundException ex)    → 404 Not Found
catch (Exception ex)               → 500 Internal Server Error (log only, generic message to client)
```

---

### ✅ Phase 5 — Angular Frontend (8 days)

**Goal:** Clean, functional UI that proves Angular Material + NgRx + role-based routing.

**Core Module** (`core/`)
- [ ] `auth.service.ts` — login, logout, token storage (sessionStorage), role extraction from JWT
- [ ] `api.service.ts` — base HTTP wrapper with generic `get<T>`, `post<T>`, `put<T>`, `delete<T>`
- [ ] `jwt.interceptor.ts` — attach `Authorization: Bearer <token>` to every request
- [ ] `auth.guard.ts` — redirect to login if no valid token
- [ ] `role.guard.ts` — redirect if user lacks required role
- [ ] `error.interceptor.ts` — catch 401 (trigger refresh), 403 (show forbidden page)

**App Shell**
- [ ] `app.component.ts` — sidenav layout with `mat-sidenav` + `mat-toolbar`
- [ ] Side nav links filtered by role (Employee sees fewer options than Admin)

**Feature: Auth** (`features/auth/`)
- [ ] `login.component.ts` — reactive form, dispatches `AuthActions.login`, shows error state

**Feature: Dashboard** (`features/dashboard/`)
- [ ] `dashboard.component.ts` — summary cards + 2 charts
- [ ] Summary cards: Total Assets, Assigned, Available, Open Issues
- [ ] Chart 1: Assets by Status (doughnut using Chart.js)
- [ ] Chart 2: Assignments by Department (bar chart)
- [ ] "Warranty Expiring Soon" table — assets with warranty within 30 days

**Feature: Assets** (`features/assets/`)
- [ ] `asset-list.component.ts` — `mat-table` + `mat-sort` + `mat-paginator` + status filter chips
- [ ] `asset-detail.component.ts` — full detail + assignment history table + active issue
- [ ] `asset-form.component.ts` — create/edit form (Admin only) with category/vendor dropdowns
- [ ] `assign-dialog.component.ts` — `mat-dialog` to select employee + add notes
- [ ] `return-dialog.component.ts` — confirm return dialog

**Feature: Assignments** (`features/assignments/`)
- [ ] `my-assignments.component.ts` — Employee: what I currently hold
- [ ] `team-assignments.component.ts` — Manager: filterable team view
- [ ] `all-assignments.component.ts` — Admin/Auditor: full table with export

**Feature: Maintenance** (`features/maintenance/`)
- [ ] `maintenance-list.component.ts` — filterable by status, asset, vendor
- [ ] `maintenance-form.component.ts` — log new maintenance record
- [ ] Status update action buttons: "Mark In Progress", "Complete", "Cancel"

**Feature: Issues** (`features/issues/`)
- [ ] `issue-list.component.ts` — Admin/Manager see all; Employee sees own
- [ ] `submit-issue.component.ts` — Employee submits issue against their assigned asset
- [ ] Priority badge (mat-chip with colour coding)

**Feature: Vendors** (`features/vendors/`)
- [ ] `vendor-list.component.ts` — table with search
- [ ] `vendor-form.component.ts` — create/edit (Admin only)

**Feature: Admin** (`features/employees/`)
- [ ] `employee-list.component.ts` — Admin + Manager read; Admin writes
- [ ] `employee-form.component.ts` — create employee + linked ApplicationUser

---

### ✅ Phase 6 — Unit Tests (2 days)

**Goal:** 15–20 meaningful tests that demonstrate judgment. Quality over quantity.

**NuGet Packages**
```bash
cd tests/AssetFlow.Tests
dotnet add package Moq
dotnet add package FluentAssertions
dotnet add package Microsoft.EntityFrameworkCore.InMemory
```

**Domain Tests** (`Unit/Domain/`)
- [ ] `AssetTests.cs`
  - `Assign_WhenAvailable_ShouldSetStatusAssigned`
  - `Assign_WhenAlreadyAssigned_ShouldThrowAssetAlreadyAssignedException`
  - `Assign_WhenUnderMaintenance_ShouldThrowAssetNotAvailableException`
  - `Return_WhenAssigned_ShouldSetStatusAvailable`
  - `Retire_WhenAssigned_ShouldThrowAssetCurrentlyAssignedException`
  - `Retire_WhenAvailable_ShouldSetStatusRetired`
  - `Dispose_WhenNotRetired_ShouldThrowInvalidStatusTransitionException`
- [ ] `AssetTagTests.cs`
  - `Create_WithValidFormat_ShouldSucceed`
  - `Create_WithInvalidFormat_ShouldThrowArgumentException`

**Application Handler Tests** (`Unit/Application/`)
- [ ] `AssignAssetHandlerTests.cs`
  - Mock `IUnitOfWork`, `IAssetRepository`, `IAssetAssignmentRepository`
  - `Handle_ValidRequest_ShouldCallAddAssignmentAndSaveChanges`
  - `Handle_AssetNotFound_ShouldThrowKeyNotFoundException`
  - `Handle_AssetNotAvailable_ShouldThrowAssetNotAvailableException`
  - `Handle_AlreadyAssigned_ShouldThrowAssetAlreadyAssignedException`
- [ ] `ReturnAssetHandlerTests.cs`
  - `Handle_WhenActiveAssignmentExists_ShouldCloseAssignmentAndReturnAsset`
  - `Handle_WhenNoActiveAssignment_ShouldThrowInvalidOperationException`

**Controller Tests** (`Unit/API/`)
- [ ] `AssetsControllerTests.cs`
  - Mock `IMediator`
  - `GetAll_ShouldReturn200WithPagedResult`
  - `Assign_ValidPayload_ShouldReturn200`
  - `Assign_AsAuditor_ShouldReturn403Forbidden`

---

### ✅ Phase 7 — CI/CD Pipeline (1 day)

> **Decision:** both workflows are `workflow_dispatch` only. CI does **not** auto-run on PRs or push. Before merging a PR, manually trigger CI on the PR branch in the Actions tab.

**`.github/workflows/ci.yml`** — manual trigger, defaults to `develop`
```yaml
name: CI
on:
  workflow_dispatch:
    inputs:
      ref:
        description: "Branch or tag to build"
        required: false
        default: "develop"
        type: string
      include_angular:
        description: "Also build the Angular SPA"
        required: false
        default: true
        type: boolean
jobs:
  build-and-test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
        with: { ref: ${{ inputs.ref }} }
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '10.0.x' }
      - run: dotnet restore
      - run: dotnet build --no-restore --configuration Release
      - run: dotnet test --no-build --configuration Release --verbosity normal
      - uses: actions/setup-node@v4
        with: { node-version: '20' }
      - if: inputs.include_angular
        run: cd assetflow-ui && npm ci && npm run build
```

**`.github/workflows/cd.yml`** — manual trigger, **build-only (no deploy)**

> **Project decision:** AssetFlow is a portfolio sample, runs locally only (Cosmos DB Emulator). CD is therefore a publish-and-upload-artifact job, not a deploy job. Re-introducing an actual Azure deploy step would require provisioning App Service + Cosmos DB account + Key Vault + secrets — explicitly out of scope.

```yaml
name: CD
on:
  workflow_dispatch:
    inputs:
      ref:
        description: "Branch or tag to build and publish"
        required: true
        type: string
      angular_target:
        description: "Angular build target"
        required: false
        default: "static"
        type: choice
        options: [skip, static]
jobs:
  build-and-publish:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
        with: { ref: ${{ inputs.ref }} }
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '10.0.x' }
      - run: dotnet restore
      - run: dotnet build --no-restore --configuration Release
      - run: dotnet test --no-build --configuration Release --verbosity normal
      - run: dotnet publish src/AssetFlow.API -c Release -o ./publish --no-build
      - uses: actions/upload-artifact@v4
        with: { name: assetflow-api-publish, path: ./publish }
```

**GitHub Secrets to Configure** (repo → Settings → Secrets and Variables → Actions)
- [ ] *(none required for portfolio mode)* — when production deploy is reintroduced, add `AZURE_WEBAPP_PUBLISH_PROFILE_*` and `COSMOS_CONNECTION_STRING`

**Manual runbook** — record in `docs/RUNLOG.md` after each successful run:
| When | What | Inputs | Outcome |
|---|---|---|---|
| Before merging PR | CI | `ref = <pr-branch>` | ✅/❌ |
| After merge to `develop` (or on demand) | CD | `ref = develop` | ✅/❌ |
| Before cutting `v*` tag | CD | `ref = <release-branch>` | ✅/❌ |

---

### ✅ Phase 8 — README & Polish (1 day)

**README Sections (in order)**
1. App name + one-line description + tech stack badges
2. **Live Demo** — Azure URL + seeded login credentials (Admin / Manager / Employee / Auditor)
3. **Architecture Diagram** — Mermaid diagram (renders on GitHub) or linked PNG
4. **Tech Stack table** — Backend / Frontend / Database / CI/CD / Hosting
5. **Key Design Decisions** — 3–4 bullets: Clean Architecture rationale, why MediatR, append-only assignment history
6. **Getting Started** — local setup in under 10 commands
7. **API Reference** — link to live Swagger UI on Azure
8. **Test Coverage** — `dotnet test` output screenshot or badge

**Tech Badges**
```markdown
![.NET 8](https://img.shields.io/badge/.NET_8-512BD4?style=flat&logo=dotnet)
![Angular 17](https://img.shields.io/badge/Angular_17-DD0031?style=flat&logo=angular)
![Azure](https://img.shields.io/badge/Azure-0078D4?style=flat&logo=microsoftazure)
![EF Core](https://img.shields.io/badge/EF_Core_8-512BD4?style=flat)
![GitHub Actions](https://img.shields.io/badge/GitHub_Actions-2088FF?style=flat&logo=githubactions&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=flat&logo=microsoftsqlserver)
```

**Mermaid Architecture Diagram** (paste directly into README)
```mermaid
graph TD
    UI[Angular 17 + NgRx]
    API[ASP.NET Core 8 API]
    APP[Application Layer\nMediatR · FluentValidation]
    DOM[Domain Layer\nEntities · Value Objects · Rules]
    INF[Infrastructure\nEF Core · Identity · JWT]
    DB[(Azure SQL)]
    AZ[Azure App Service]
    GH[GitHub Actions\nCI/CD]

    UI -->|HTTP + JWT| API
    API --> APP
    APP --> DOM
    INF --> APP
    INF --> DB
    API -.->|hosted on| AZ
    GH -.->|deploys to| AZ
```

**Demo Credentials**
| Role | Email | Password |
|---|---|---|
| IT Admin | `admin@assetflow.dev` | `Admin@123` |
| Manager | `manager@assetflow.dev` | `Manager@123` |
| Employee | `employee@assetflow.dev` | `Employee@123` |
| Auditor | `auditor@assetflow.dev` | `Auditor@123` |

---

## Azure Resource Checklist

| Resource | Name | Tier | Est. Monthly Cost |
|---|---|---|---|
| Resource Group | `rg-assetflow-prod` | — | Free |
| App Service Plan | `asp-assetflow` | F1 Free | Free |
| App Service | `assetflow-api` | — | Free (on F1) |
| SQL Server | `sql-assetflow` | — | Free |
| SQL Database | `assetflow-db` | Basic | ~$5 CAD |
| Key Vault | `kv-assetflow` | Standard | ~$1 CAD |
| **Total** | | | **~$6 CAD/month** |

---

## GitHub Hygiene Checklist

From the GitHub Portfolio Strategy — actions that directly increase profile visibility:

- [ ] Profile README (`andreak3779/andreak3779`) — tech focus, AI-200 cert pursuit, contact links
- [ ] Pin `assetflow` immediately (even with only a README scaffold) as one of 6 pinned repos
- [ ] Commit messages: imperative, present tense — "Add asset status transition guards" not "fixed stuff"
- [ ] Branch names: `feature/phase-1-domain-layer`, `feature/phase-3-ef-core-migrations`
- [ ] Tag releases: `v0.1.0` when API is functional; `v1.0.0` at full deployment
- [ ] At least one commit every 3–4 days — documentation updates count toward contribution graph
- [ ] Zero "WIP" commit messages on `main` — squash or amend before merging

---

## Build Sequence

Work in this order to stay unblocked at every step:

```
Phase 0 (foundation)
  → Phase 1 (domain entities + interfaces)
    → Phase 3 partial (DbContext + entity configs only — needed for migrations)
      → Phase 2 (application commands + queries)
        → Phase 3 complete (repositories + JWT service)
          → Phase 4 (API controllers)
            → Phase 6 (unit tests — lock the API contract before building UI)
              → Phase 5 (Angular frontend)
                → Phase 7 (CI/CD)
                  → Phase 8 (README + polish)
```

> **Why DbContext before Application layer?**  
> `dotnet ef migrations add` requires the Infrastructure project to compile against a running DbContext. Build the context and entity configurations first so migrations work throughout development — they document the schema evolution and hiring managers will read them.
