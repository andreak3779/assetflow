# AssetFlow — Pass B Plan (P2.2–P2.5 + reconciliation items)

> Sequenced plan for the entity-shape reconciliation work. Each sub-step
> is one commit with `dotnet test` green at the end. No CI runs in
> between — `dotnet test` is the safety net. Effort estimates assume
> 20+ hrs/wk focus on a single dev (you, on this machine, against the
> Cosmos DB Emulator in Docker).

## Source-of-truth references

- `docs/AssetFlow_Project_Plan.md` — the canonical domain model (target shape)
- `docs/AssetFlow_STATUS.md` — what's actually in `main` right now
- This document — the sequenced work plan that bridges the two

## Goals

1. Land P2.2, P2.3, P2.4, P2.5 from the status doc.
2. Fold in 5 reconciliation items found during the plan audit
   (`AssetFlow_STATUS.md` Section 3 / reconciliation table items 4–8).
3. Keep `dotnet test` green at every commit boundary.
4. Update `AssetFlow_Project_Plan.md` to match the code's better naming
   and the new fields, in the same commits.

## Sequencing

One commit per sub-step. Each commit:
1. Code changes (entity → config → handler → DTO → validator → builder → tests)
2. `dotnet build` clean
3. `dotnet test` green
4. Plan-doc update if naming/structure changed (small commit-on-commit)

---

### B1 — Employee + Department org structure + AssetAssignment.Notes + Asset shape cleanup + P2.5 (~4 hrs)

**Status doc items:** P2.2, P2.5
**Audit reconciliation:** #5 (Asset fields), #7 (AssetAssignment.Notes)

**Code changes:**

- `Domain/Entities/Employee.cs`
  - Add `DepartmentId : Guid?` (nullable FK → Department)
  - Add `ManagerId : Guid?` (nullable self-ref FK → Employee)
  - Extend `Create(...)` overload to accept both
- `Domain/Entities/Department.cs`
  - Add `ManagerId : Guid?` (FK → Employee)
  - Extend `Create(...)` overload to accept it
- `Domain/Entities/Asset.cs`
  - Add `Description : string?`
  - Add `PurchaseCost : decimal?`
  - Rename `WarrantyExpiresAt : DateTimeOffset?` → `WarrantyExpiry : DateOnly?`
    *(Cosmos provider handles DateOnly natively; verified in P0.0)*
  - Extend `Create(...)` and `UpdateDetails(...)` for the new/renamed fields
- `Domain/Entities/AssetAssignment.cs`
  - Add `Notes : string?` (settable at construction only — assignment rows
    are append-only per the plan's audit-trail rule)
- `Data/Configurations/EmployeeConfiguration.cs`
  - `HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict)`
  - Self-ref: `HasOne(e => e.Manager).WithMany().HasForeignKey(e => e.ManagerId).OnDelete(DeleteBehavior.Restrict)`
- `Data/Configurations/DepartmentConfiguration.cs`
  - `HasOne(d => d.Manager).WithMany().HasForeignKey(d => d.ManagerId).OnDelete(DeleteBehavior.Restrict)`
- `Data/Configurations/AssetConfiguration.cs`
  - `Property(a => a.WarrantyExpiry).HasConversion(d => d.HasValue ? d.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null, v => v.HasValue ? DateOnly.FromDateTime(v.Value) : (DateOnly?)null)`
    *(explicit DateOnly ↔ DateTime conversion because the Cosmos provider
    stores DateOnly as DateTime under the hood; the round-trip must be exact)*
- `Data/Configurations/AssetAssignmentConfiguration.cs`
  - Add `Property(a => a.Notes).IsRequired(false)`
- `Application/Commands/CreateEmployeeCommand.cs`
  - Add `DepartmentId`, `ManagerId` to the record
- `Application/Handlers/CreateEmployeeHandler.cs`
  - Pass them through to `Employee.Create(...)`
- `Application/Dtos/EmployeeDto.cs`
  - Surface `DepartmentId`, `ManagerId`
- `Application/Dtos/AssignmentDtos.cs` (or wherever `AssetAssignmentDto` lives)
  - Surface `Notes`
- `Application/Validators/CreateEmployeeValidator.cs`
  - Rule: `DepartmentId` if present must not be `Guid.Empty`
  - Rule: `ManagerId` if present must not equal `Id` (no self-management)
- `Application/Abstractions/IEmployeeRepository.cs`
  - Add `Task<IReadOnlyList<Employee>> GetDirectReportsAsync(Guid managerId, CancellationToken ct = default)`
- `Infrastructure/Repositories/EmployeeRepository.cs`
  - Implement `GetDirectReportsAsync` via `_db.Employees.Where(e => e.ManagerId == managerId).ToListAsync(...)`
- `tests/AssetFlow.Tests/Fakes/FakeEmployeeRepository.cs`
  - Add the same method
- `Application/Abstractions/IAssetAssignmentRepository.cs`
  - Add `Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdsAsync(IEnumerable<Guid> employeeIds, CancellationToken ct = default)`
- `Infrastructure/Repositories/AssetAssignmentRepository.cs`
  - Implement via `_db.AssetAssignments.Where(a => employeeIds.Contains(a.EmployeeId) && a.ReturnedAt == null).ToListAsync(...)`
- `tests/AssetFlow.Tests/Fakes/FakeAssetAssignmentRepository.cs`
  - Add the same method
- `Application/Queries/AssetQueries.cs` (or new file)
  - Add `GetTeamAssignmentsQuery(Guid ManagerId) : IRequest<IReadOnlyList<AssetAssignmentDto>>`
- `Application/Handlers/GetTeamAssignmentsHandler.cs`
  - Resolve direct reports via `IEmployeeRepository.GetDirectReportsAsync(managerId)`
  - Fetch active assignments for those employee ids
  - Throw `UnauthorizedAccessException` if `IUserContext.UserId != managerId && role != Admin`
    *(only the manager themselves or Admin can see "their" team)*
  - Map to `AssetAssignmentDto` and return
- `Application/Validators/` — none needed (no user input shape)
- `tests/AssetFlow.Tests/Builders/EmployeeBuilder.cs`
  - Add `WithDepartment(Guid)` and `WithManager(Guid)` fluent setters
- `tests/AssetFlow.Tests/Builders/AssetBuilder.cs`
  - Add `WithDescription`, `WithPurchaseCost`, `WithWarrantyExpiry`
- `tests/AssetFlow.Tests/Unit/Domain/EmployeeTests.cs`
  - New tests: department / manager wiring, self-management rejected
- `tests/AssetFlow.Tests/Unit/Domain/DepartmentTests.cs`
  - New tests: manager wiring
- `tests/AssetFlow.Tests/Unit/Domain/AssetTests.cs`
  - Update existing tests for `WarrantyExpiresAt` → `WarrantyExpiry` rename
  - New tests: `Description`, `PurchaseCost` round-trip
- `tests/AssetFlow.Tests/Unit/Domain/AssetAssignmentTests.cs`
  - New test: `Notes` settable at construction
- `tests/AssetFlow.Tests/Unit/Application/CreateEmployeeHandlerTests.cs`
  - Update for new constructor args
- `tests/AssetFlow.Tests/Unit/Application/GetTeamAssignmentsHandlerTests.cs` (new)
  - Happy path: returns direct reports' active assignments
  - Empty team: returns empty list
  - Caller is neither the manager nor Admin: throws `UnauthorizedAccessException`
- `tests/AssetFlow.Tests/Integration/Persistence/SeedDataHostedServiceTests.cs`
  - Update if seed wires manager/department relationships

**Plan-doc updates (separate doc commit, same PR):**
- `Asset.Description`, `Asset.PurchaseCost`, `Asset.WarrantyExpiry` already in the plan ✅
  *(the plan was right; the code was behind)*
- Plan: confirm `Employee.DepartmentId`, `Employee.ManagerId`, `Department.ManagerId` — already present ✅
- Plan: add `AssetAssignment.Notes` to the plan's table (line 96)

**Verification:**
- `dotnet test` — all green
- `dotnet run` against the emulator, `curl https://localhost:5001/api/employees`
  with an admin token, confirm new fields round-trip

**Risk:** **High.** Biggest surface area in the project after P0.

---

### B2 — AssetIssue extensions (~1.5 hrs)

**Status doc items:** P2.3
**Audit reconciliation:** #6 (`ResolvedByUserId`)

**Code changes:**

- `Domain/Entities/AssetIssue.cs`
  - Add `Title : string` (required)
  - Add `Priority : IssuePriority` (enum, already declared in B0 / P2.1)
  - Replace `ReportedBy : string` with `ReportedByEmployeeId : Guid` (FK → Employee)
  - Add `ResolvedByUserId : string?` (FK → ApplicationUser; nullable, set on `Resolve()`)
  - Extend `Create(...)` to take all four
  - Update `StartProgress()` / `Resolve()` / `Close()` signatures for the new audit field
- `Data/Configurations/AssetIssueConfiguration.cs`
  - `Property(i => i.Priority).HasConversion<string>()`
  - `HasOne(i => i.ReportedByEmployee).WithMany().HasForeignKey(i => i.ReportedByEmployeeId).OnDelete(DeleteBehavior.Restrict)`
- `Application/Commands/CreateAssetIssueCommand.cs`
  - Replace `ReportedBy : string` with `ReportedByEmployeeId : Guid`
  - Add `Title`, `Priority`
- `Application/Commands/UpdateIssueStatusCommand.cs`
  - No change (the status update doesn't touch the new fields)
- `Application/Handlers/CreateAssetIssueHandler.cs`
  - Pass new fields through; resolve `ResolvedByUserId` from `IUserContext` when transitioning to `Resolved`
- `Application/Handlers/UpdateIssueStatusHandler.cs`
  - Set `ResolvedByUserId` when transitioning to `Resolved`
- `Application/Dtos/AssetIssueDto.cs`
  - Surface all new fields
- `Application/Validators/CreateAssetIssueValidator.cs`
  - Rule: `Title` required, max length 200
  - Rule: `Priority` must be a defined enum value (FluentValidation's `IsInEnum()`)
  - Rule: `ReportedByEmployeeId` must not be `Guid.Empty`
- `tests/AssetFlow.Tests/Builders/AssetIssueBuilder.cs`
  - Replace `WithReportedBy(string)` with `WithReportedByEmployeeId(Guid)`
  - Add `WithTitle`, `WithPriority`
- `tests/AssetFlow.Tests/Unit/Domain/AssetIssueTests.cs`
  - New tests: `Title` required, `Priority` enum round-trip, `ResolvedByUserId` set on resolve
- `tests/AssetFlow.Tests/Unit/Application/CreateAssetIssueHandlerTests.cs`
  - Update for new args
- `tests/AssetFlow.Tests/Unit/Application/UpdateIssueStatusHandlerTests.cs`
  - Update for `ResolvedByUserId` set on resolve
- `tests/AssetFlow.Tests/Integration/Persistence/SeedDataHostedServiceTests.cs`
  - Update if seed creates issues

**Plan-doc updates:**
- `AssetIssue.Title`, `Priority`, `ReportedByEmployeeId`, `ResolvedByUserId` — already in the plan ✅
- Plan: `IssueStatus` → `AssetIssueStatus` rename (audit item #1) — already in scope as a one-line edit

**Verification:**
- `dotnet test` — all green
- `curl POST /api/issues` (when IssuesController lands in P3) — out of scope here; this commit only fixes the shape

**Risk:** Medium. Smaller surface than B1.

---

### B3 — MaintenanceRecord extensions + InProgress state (~2.5 hrs)

**Status doc items:** P2.4
**Audit reconciliation:** #4 (`MaintenanceStatus.InProgress`), #8 (`Notes`)

**Code changes:**

- `Domain/Enums/MaintenanceStatus.cs`
  - Add `InProgress = 2` (between `Scheduled = 0` and `Completed = 1`)
    *WARNING: this shifts the integer values of the existing members —
    update existing `EnumCoverageTests`-style assertions. Since
    `HasConversion<string>()` is used, the storage is the string name,
    not the integer, so existing Cosmos documents are unaffected.*
- `Domain/Entities/MaintenanceRecord.cs`
  - Add `Title : string` (required)
  - Add `Type : MaintenanceType` (enum from B0 / P2.1)
  - Add `Cost : decimal?`
  - Add `LoggedByUserId : string?` (set from `IUserContext` in the handler)
  - Add `VendorId : Guid?` (FK → Vendor, nullable)
  - Add `Notes : string?`
  - Replace `ScheduledAt : DateTimeOffset` → `ScheduledDate : DateOnly` (required)
  - Replace `CompletedAt : DateTimeOffset?` → `CompletedDate : DateOnly?`
  - Update `Create(...)` to take all required fields
  - Add `InProgress(IDateTimeProvider)` transition method
  - Update `Complete(...)` — when called, if `CompletedDate` not provided, default to `IDateTimeProvider.UtcNow` cast to DateOnly
  - Update `Cancel(...)` — no change to the date semantics; `CancelledAt : DateTimeOffset` stays (it's the timestamp, not a scheduled field)
- `Data/Configurations/MaintenanceRecordConfiguration.cs`
  - `Property(m => m.Type).HasConversion<string>()`
  - `Property(m => m.Status).HasConversion<string>()` *(already in place, verify)*
  - DateOnly mapping for `ScheduledDate` / `CompletedDate` (same pattern as B1's `Asset.WarrantyExpiry`)
  - `HasOne(m => m.Vendor).WithMany().HasForeignKey(m => m.VendorId).OnDelete(DeleteBehavior.SetNull)`
- `Application/Commands/CreateMaintenanceRecordCommand.cs`
  - Add `Title`, `Type`, `ScheduledDate : DateOnly`, `Cost?`, `VendorId?`, `Notes?`
  - Drop the implicit "ScheduledAt = now" behaviour — `ScheduledDate` is now a required input
- `Application/Commands/CompleteMaintenanceCommand.cs`
  - Add optional `CompletedDate : DateOnly?` (defaults to today if not provided)
- `Application/Handlers/CreateMaintenanceRecordHandler.cs`
  - Pass new fields through; set `LoggedByUserId` from `IUserContext`
- `Application/Handlers/CompleteMaintenanceHandler.cs`
  - Pass `CompletedDate` through
- `Application/Dtos/MaintenanceRecordDto.cs`
  - Surface all new fields
- `Application/Validators/CreateMaintenanceRecordValidator.cs`
  - Rule: `Title` required, max length 200
  - Rule: `Type` must be a defined enum value
  - Rule: `ScheduledDate` not in past *(this is the rule the status doc
    specifically called out as missing — explicit deliverable of P2.4)*
  - Rule: `Cost` if present must be ≥ 0
- `Application/Validators/` — possibly `CompleteMaintenanceValidator.cs`
  - Rule: `CompletedDate` if present must be ≥ `ScheduledDate`
- `tests/AssetFlow.Tests/Builders/MaintenanceRecordBuilder.cs`
  - Replace `WithDescription(string)` with separate `WithTitle`, `WithDescription`,
    `WithType`, `WithScheduledDate`, `WithCost`, `WithVendor`, `WithNotes`
- `tests/AssetFlow.Tests/Unit/Domain/MaintenanceRecordTests.cs`
  - New tests: `InProgress` transition valid + invalid; `Title` required;
    `ScheduledDate` setter; `CompletedDate` defaults; state machine
- `tests/AssetFlow.Tests/Unit/Application/CreateMaintenanceRecordHandlerTests.cs`
  - Update for new args + the new validator rule (ScheduledDate not in past)
- `tests/AssetFlow.Tests/Unit/Application/CompleteMaintenanceHandlerTests.cs`
  - Update for `CompletedDate`
- `tests/AssetFlow.Tests/Unit/Application/Validators/CreateMaintenanceRecordValidatorTests.cs`
  - New test: `ScheduledDate` in past → validation error
  - New test: `Type` invalid enum → validation error
- `tests/AssetFlow.Tests/Integration/Persistence/SeedDataHostedServiceTests.cs`
  - Update if seed creates maintenance records

**Plan-doc updates:**
- `MaintenanceStatus` in the plan (`Scheduled / InProgress / Completed / Cancelled`) — already in the plan ✅
- `MaintenanceRecord.Title`, `Type`, `ScheduledDate`, `CompletedDate`, `Cost`, `LoggedByUserId`, `VendorId`, `Notes` — already in the plan ✅

**Verification:**
- `dotnet test` — all green
- Manual: `MaintenanceRecord.Create(...)` with a past `ScheduledDate` should fail the validator before reaching the entity

**Risk:** **High.** State-machine change (`InProgress` added) + DateOnly migration + multiple new fields. Test the date-only conversion on the emulator specifically — round-trip a `DateOnly` value through Cosmos and read it back to confirm no off-by-one (timezone) bugs.

---

### B4 — Final sweep + status doc + sanity (~45 min)

**Code changes:**

- `dotnet test` — full suite green end-to-end
- `dotnet run` against the emulator, then for each controller:
  - `POST /api/assets` → create with `description`, `purchaseCost`, `warrantyExpiry`
  - `GET /api/assets/{id}` → confirm round-trip
  - `POST /api/issues` (when controller lands in P3 — skip if not yet built)
  - `POST /api/maintenance` (same — skip if not yet built)
  - `GET /api/assignments/team` with manager token → confirm direct-reports query works
- Delete the cosmos container in the Data Explorer (`http://localhost:1234`)
  and re-run `dotnet run` — confirm `CosmosBootstrapper` recreates the schema
  with all new fields and `SeedDataHostedService` re-seeds idempotently

**Doc changes:**

- `docs/AssetFlow_STATUS.md`:
  - P2.2, P2.3, P2.4, P2.5 all ✅
  - Headline status table updates (Phase 1 → ~100%, Phase 3 → ~95%)
  - Section 5 (effort estimate) — remove the P2 line
- `docs/AssetFlow_Project_Plan.md`:
  - Reconcile audit items #1 (rename `IssueStatus` → `AssetIssueStatus`),
    #2 (assign/return role → `ManagerOrAbove`),
    #3 (vendor/category/employee read role → `Authenticated`),
    #9 (`WarrantyExpiry` rename already in plan),
    #10 (CI/CD de-scoped note),
    #12 (`Location` entity out of scope)

**Verification:**
- Final `dotnet test` run with all P0–P2 tests green
- `git log` shows 4 well-named commits (B1, B2, B3, B4) plus the doc commit

**Risk:** Low.

---

## Updated effort estimate

| Step | Time | Risk |
|---|---|---|
| B1 — Employee + Department + Asset cleanup + P2.5 | 4 hrs | **High** |
| B2 — AssetIssue | 1.5 hrs | Medium |
| B3 — MaintenanceRecord + InProgress | 2.5 hrs | **High** |
| B4 — Sweep + docs | 45 min | Low |
| **Total** | **~9 hrs** | |

Up from the original ~7–8 hr Pass B estimate due to the reconciliation items
(Audit #4 InProgress adds ~30 min; #5 Asset shape adds ~30 min; #6 ResolvedByUserId adds ~15 min; #7 AssetAssignment.Notes adds ~15 min; #8 MaintenanceRecord.Notes adds ~15 min).

## Recommended session split

- **Session 1:** B1 (~4 hrs focused — the biggest one)
- **Session 2:** B2 + B3 together (~4 hrs — they're independent entities)
- **Session 3:** B4 + status/plan doc updates (~45 min)

Each session ends with `dotnet test` green, so a context switch mid-session
is safe.
