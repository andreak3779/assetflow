# AssetFlow — Week 5
## Angular Remaining Features & Integration Test Suite
**Phases covered:** Phase 5 (second half) · Phase 6
**Estimated days:** 6

---

## Goal This Week

Complete all remaining Angular feature modules spec-first, then assemble the full backend integration test suite and add a coverage gate to the CI configuration. By end of week every user flow is testable and `dotnet test` enforces a coverage threshold.

## What You Will Have Built by Friday

- Assignments, Maintenance, Issues, Vendors, and Employees features — all spec-first
- Role-scoped views verified in specs for all four roles
- Full backend HTTP integration test suite (30+ integration tests)
- Coverage report generated locally — Domain + Application at 80%+
- `npm test` and `dotnet test` both green

---

## Suggested Daily Rhythm

| Day | Focus |
|---|---|
| Monday | Assignments feature (spec → implementation) |
| Tuesday | Maintenance + Issues features (spec → implementation) |
| Wednesday | Vendors + Employees + role nav polish (spec → implementation) |
| Thursday | Integration test suite — fill out all controller tests |
| Friday | Coverage report + threshold configuration + review |
| Saturday | PR review, gap-fill any red specs, final green run |

---

## ✅ Phase 5 (Second Half) — Remaining Angular Features

### Remaining NgRx Stores (Tests First)

For each remaining store, write reducer + selector tests before effects:

- [ ] **Assignments store** — `assignment.reducer.spec.ts` → reducer; `assignment.effects.spec.ts` → effects
- [ ] **Maintenance store** — reducer + effects specs
- [ ] **Issues store** — reducer + effects specs
- [ ] **Vendors store** — reducer + effects specs
- [ ] **Employees store** — reducer + effects specs

Pattern (same as Week 4 for auth/assets — reuse the structure):

```typescript
// src/app/store/assignments/assignment.reducer.spec.ts
describe('assignmentReducer', () => {
  it('should set loading true on LoadMyAssignments', () => {
    const state = assignmentReducer(
      initialAssignmentState,
      AssignmentActions.loadMyAssignments()
    );
    expect(state.loading).toBe(true);
  });

  it('should populate myAssignments on success', () => {
    const assignments = [{ id: '1', assetTag: 'AST-00001', /* ... */ }];
    const state = assignmentReducer(
      { ...initialAssignmentState, loading: true },
      AssignmentActions.loadMyAssignmentsSuccess({ assignments })
    );
    expect(state.myAssignments).toHaveLength(1);
    expect(state.loading).toBe(false);
  });
});
```

---

### Feature: Assignments (Spec-First)

```typescript
// src/app/features/assignments/my-assignments.component.spec.ts
describe('MyAssignmentsComponent', () => {
  it('should dispatch LoadMyAssignments on init', () => { /* ... */ });

  it('should render a row for each active assignment', () => {
    // Set store with 2 active assignments
    // Assert: 2 table rows rendered
  });

  it('should show empty state when no assignments', () => {
    // Set store with empty array
    // Assert: empty-state component visible, table hidden
  });

  it('should link each row to the asset detail page', () => {
    // Assert: each row has routerLink to /assets/:assetId
  });
});
```

```typescript
// src/app/features/assignments/team-assignments.component.spec.ts
describe('TeamAssignmentsComponent', () => {
  it('should dispatch LoadTeamAssignments on init', () => { /* ... */ });

  it('should filter assignments by employee name when search input changes', () => {
    // Set store with 3 assignments from 2 employees
    // Type employee name in search input
    // Assert: only matching rows visible
  });
});
```

```typescript
// src/app/features/assignments/all-assignments.component.spec.ts
describe('AllAssignmentsComponent', () => {
  it('should dispatch LoadAllAssignments on init', () => { /* ... */ });

  it('should show Active Only toggle defaulting to true', () => { /* ... */ });

  it('should dispatch with includeReturned=true when toggle is off', () => { /* ... */ });
});
```

- [ ] Specs written → all three assignment components implemented → GREEN

---

### Feature: Maintenance (Spec-First)

```typescript
// src/app/features/maintenance/maintenance-list.component.spec.ts
describe('MaintenanceListComponent', () => {
  it('should dispatch LoadMaintenanceRecords on init', () => { /* ... */ });

  it('should show Log Maintenance button only for Admin role', () => {
    // Admin: button visible. Employee: button absent.
  });

  it('should filter records by status when chip selected', () => { /* ... */ });

  it('should show Complete button only for InProgress records', () => {
    // Assert: Scheduled records have no Complete button
    // Assert: InProgress records have Complete button
  });
});
```

```typescript
// src/app/features/maintenance/maintenance-form.component.spec.ts
describe('MaintenanceFormComponent (Dialog)', () => {
  it('should disable submit when form is invalid', () => { /* ... */ });

  it('should not allow ScheduledDate in the past', () => {
    // Enter yesterday as scheduled date
    // Assert: form.invalid, error message shown
  });

  it('should dispatch CreateMaintenanceRecord with form values on submit', () => { /* ... */ });
});
```

- [ ] Specs written → `maintenance-list.component.ts` + `maintenance-form.component.ts` → GREEN

---

### Feature: Issues (Spec-First)

```typescript
// src/app/features/issues/issue-list.component.spec.ts
describe('IssueListComponent', () => {
  it('Admin should see all issues with employee name column', () => {
    // Set Admin role in store
    // Assert: employee name column visible
  });

  it('Employee should see only own issues, no employee name column', () => {
    // Set Employee role, store with 3 issues (2 theirs, 1 other)
    // Assert: only 2 rows, no employee name column
  });

  it('should colour priority chips correctly', () => {
    // Critical: red. Low: grey.
  });
});
```

```typescript
// src/app/features/issues/submit-issue.component.spec.ts
describe('SubmitIssueComponent', () => {
  it('should only list assets currently assigned to the logged-in employee', () => {
    // Store has 5 assets but only 2 assigned to current user
    // Assert: asset dropdown has 2 options
  });

  it('should dispatch CreateIssue on submit', () => { /* ... */ });
});
```

- [ ] Specs written → issue components implemented → GREEN

---

### Feature: Vendors (Spec-First)

```typescript
// src/app/features/vendors/vendor-list.component.spec.ts
describe('VendorListComponent', () => {
  it('should show Add Vendor button only for Admin', () => { /* ... */ });

  it('should filter vendors by name search input (client-side)', () => {
    // 3 vendors in store: Dell, HP, Lenovo
    // Type "HP" in search
    // Assert: 1 visible row
  });
});
```

- [ ] Specs written → vendor components implemented → GREEN

---

### Feature: Employees (Spec-First)

```typescript
// src/app/features/employees/employee-list.component.spec.ts
describe('EmployeeListComponent', () => {
  it('Manager should see employees pre-filtered to their department', () => {
    // Set Manager role with departmentId
    // Assert: dispatch called with department filter
  });

  it('Admin should see all employees without department filter', () => { /* ... */ });
});
```

- [ ] Specs written → employee components implemented → GREEN

---

### Role-Scoped Navigation Specs

```typescript
// src/app/app.component.spec.ts
describe('AppComponent navigation', () => {
  it('should show Vendors link only for Admin', () => {
    // Set Admin state: link visible
    // Set Employee state: link absent
  });

  it('should route Assignments link to /my for Employee', () => {
    // Set Employee role
    // Assert: assignments nav href = /assignments/my
  });

  it('should route Assignments link to /team for Manager', () => { /* ... */ });

  it('should route Assignments link to /all for Admin', () => { /* ... */ });

  it('should hide all write action buttons from Auditor', () => {
    // Set Auditor role
    // Assert: no [data-testid*="-button"] in DOM (except Logout)
  });
});
```

---

### UX Spec — Shared Components

```typescript
// src/app/shared/status-chip.component.spec.ts
describe('StatusChipComponent', () => {
  it.each([
    ['Available', 'primary'],
    ['Assigned', 'accent'],
    ['UnderMaintenance', 'warn'],
    ['Retired', ''],
  ])('status %s should use colour %s', (status, expectedColor) => {
    // Set @Input status
    // Assert: correct mat-chip color binding
  });
});
```

```typescript
// src/app/shared/empty-state.component.spec.ts
describe('EmptyStateComponent', () => {
  it('should display provided message', () => { /* ... */ });
  it('should emit actionClicked when CTA button clicked', () => { /* ... */ });
});
```

---

## ✅ Phase 6 — Integration Test Suite & Coverage

### Fill Out All Controller Integration Tests

Complete the integration test suites started in Week 3. Each controller should have:
- One test per role verifying correct access (200 vs 403)
- One test for validation failure (400)
- One test for not-found (404)
- One happy-path test for the most complex action

```csharp
// tests/AssetFlow.Tests/Integration/Controllers/AssignmentsControllerTests.cs
public class AssignmentsControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task GetMyAssignments_AsEmployee_ShouldReturn200WithOnlyOwnAssignments()
    {
        var response = await EmployeeClient.GetAsync("/api/assignments/my");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<IEnumerable<AssetAssignmentDto>>();
        body.Should().NotBeNull();
        // All returned assignments should belong to the seeded employee user
    }

    [Fact]
    public async Task GetTeamAssignments_AsEmployee_ShouldReturn403()
    {
        var response = await EmployeeClient.GetAsync("/api/assignments/team");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAllAssignments_AsAuditor_ShouldReturn200()
    {
        var response = await AuditorClient.GetAsync("/api/assignments");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
```

```csharp
// tests/AssetFlow.Tests/Integration/Controllers/MaintenanceControllerTests.cs
public class MaintenanceControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task CreateMaintenance_AsAdmin_ShouldReturn201AndSetAssetToUnderMaintenance()
    {
        // Create an available asset, then log maintenance for it
        // Assert: 201 Created
        // Assert: GET /api/assets/{id} shows status UnderMaintenance
    }

    [Fact]
    public async Task CreateMaintenance_AsEmployee_ShouldReturn403() { /* ... */ }
}
```

```csharp
// tests/AssetFlow.Tests/Integration/Controllers/IssuesControllerTests.cs
// MaintenanceControllerTests, VendorsControllerTests, DashboardControllerTests
```

Full test list for the integration suite:

- [ ] `AssetsControllerTests` — 6 tests (from Week 3 + 2 more edge cases)
- [ ] `AssignmentsControllerTests` — 4 tests
- [ ] `AuthControllerTests` — 3 tests (valid login, invalid credentials, refresh)
- [ ] `MaintenanceControllerTests` — 3 tests
- [ ] `IssuesControllerTests` — 4 tests
- [ ] `VendorsControllerTests` — 3 tests
- [ ] `DashboardControllerTests` — 2 tests (admin view vs employee view)
- [ ] `ReportsControllerTests` — 2 tests

---

### Coverage Report

```bash
# Run with coverage collection
dotnet test --collect:"XPlat Code Coverage" --results-directory ./coverage

# Install ReportGenerator for local HTML report
dotnet tool install --global dotnet-reportgenerator-globaltool

# Generate HTML report
reportgenerator \
    -reports:"./coverage/**/coverage.cobertura.xml" \
    -targetdir:"./coverage/report" \
    -reporttypes:Html

# Open ./coverage/report/index.htm
```

Target coverage thresholds:
| Layer | Target |
|---|---|
| Domain | 90%+ (pure business logic — should be fully tested) |
| Application | 80%+ (handlers and validators) |
| Infrastructure | 60%+ (repositories tested via integration tests) |
| API | 70%+ (controllers tested via integration tests) |

Add a `.coveragerc` or `coverlet.runsettings` to enforce minimum thresholds — this runs in CI Week 6.

---

### Angular Coverage

```bash
npm run test:coverage
```

Target: 70% line coverage across all feature components. Check the report for untested branches — common gaps are error state rendering and empty state components.

---

### Week 5 Wrap-Up Checklist

**Angular:**
- [ ] `npm test` green — 70+ specs passing
- [ ] Every component has a spec file (zero components without coverage)
- [ ] Role-scoped rendering verified in specs for all four roles
- [ ] No spec imports the real `HttpClient` — all HTTP is mocked via store or `HttpTestingController`

**.NET:**
- [ ] `dotnet test` green — 80+ tests across all layers
- [ ] Every controller has integration tests for at least Admin, Employee/Auditor access levels
- [ ] Coverage report generated — Domain layer at 90%+
- [ ] No test uses magic strings for user IDs or asset IDs — all from `IntegrationTestSeedData` constants
- [ ] Feature branch merged to `develop` via PR

---

## Common TDD Gotchas This Week

**Integration test order independence.** Each integration test must be independent — set up what it needs, tear nothing down (the in-memory DB resets per factory instance). Never rely on a previous test having created a record.

**`IClassFixture` vs `IAsyncLifetime`.** Use `IClassFixture<AssetFlowWebAppFactory>` to share one factory instance across all tests in a class (fast). Use `IAsyncLifetime` on the factory itself to run async seed logic. Do not put seed logic in individual test constructors.

**Angular: avoid `TestBed.get` in favour of `TestBed.inject`.** The former is deprecated. Always use `TestBed.inject(SomeService)` for retrieving services in test setup.

**Coverage gaps in effects.** NgRx effects are the hardest Angular code to get high coverage on. Use `provideMockActions` and `hot`/`cold` observables from `jasmine-marbles` (or the Jest equivalent) to test effect observable sequences. Don't skip effect tests — they handle the error paths that are otherwise invisible.
