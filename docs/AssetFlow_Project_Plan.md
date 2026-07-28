# AssetFlow — IT Asset & Equipment Tracker
## Project Plan · TDD & Testable Architecture Edition
### Senior Full-Stack .NET Developer Portfolio · June 2026

---

## TDD Methodology

Every feature in AssetFlow follows the **Red → Green → Refactor** cycle:

1. **Red** — Write a failing test that describes the exact behaviour you want
2. **Green** — Write the minimum code required to make the test pass — no more
3. **Refactor** — Clean up without changing behaviour; tests stay green throughout

Tests are not written after the fact. Each phase opens with test shells, and the implementation follows. The test suite is the living specification of the system.

---

## Testable Architecture Patterns

These patterns make the codebase deterministic and independently testable at every layer.

### IDateTimeProvider
Never call `DateTime.UtcNow` or `DateTimeOffset.UtcNow` directly in domain or application code. Inject a provider instead so tests control time:

```csharp
// Domain/Interfaces/IDateTimeProvider.cs
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}

// Infrastructure/Services/SystemDateTimeProvider.cs
public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

// Tests/Fakes/FakeDateTimeProvider.cs
public class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);
    public void AdvanceBy(TimeSpan duration) => UtcNow = UtcNow.Add(duration);
}
```

### Test Data Builders
Avoid brittle `new Asset(...)` calls scattered across tests. Builders set safe defaults and let each test express only what matters:

```csharp
// Tests/Builders/AssetBuilder.cs
public class AssetBuilder
{
    private AssetTag _tag = AssetTag.Create("AST-00001");
    private string _name = "Test Laptop";
    private Guid _categoryId = Guid.NewGuid();
    private Guid? _vendorId = null;

    public AssetBuilder WithTag(string tag) { _tag = AssetTag.Create(tag); return this; }
    public AssetBuilder WithName(string name) { _name = name; return this; }
    public AssetBuilder WithCategory(Guid id) { _categoryId = id; return this; }
    public AssetBuilder WithVendor(Guid id) { _vendorId = id; return this; }
    public AssetBuilder AsAssigned() { var a = Build(); a.AssignTo(Guid.NewGuid()); return a; } // returns built+mutated
    public Asset Build() => Asset.Create(_tag, _name, _categoryId, _vendorId);
}

// Usage in tests — reads like a sentence:
var asset = new AssetBuilder().WithTag("AST-00042").WithName("MacBook Pro").Build();
```

Create a builder for every aggregate root: `AssetBuilder`, `EmployeeBuilder`, `AssetAssignmentBuilder`, `VendorBuilder`.

### Fakes Over Mocks for Infrastructure
For repository testing, prefer a hand-written in-memory fake over Moq where the behaviour is non-trivial:

```csharp
// Tests/Fakes/FakeAssetRepository.cs
public class FakeAssetRepository : IAssetRepository
{
    private readonly List<Asset> _store = new();

    public Task<Asset?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.Id == id));

    public Task<bool> TagExistsAsync(AssetTag tag, CancellationToken ct = default)
        => Task.FromResult(_store.Any(a => a.AssetTag.Value == tag.Value));

    public Task AddAsync(Asset asset, CancellationToken ct = default)
    {
        _store.Add(asset);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Asset asset, CancellationToken ct = default)
        => Task.CompletedTask; // EF tracks by reference; fake doesn't need to do anything

    // Expose store for assertions
    public IReadOnlyList<Asset> All => _store.AsReadOnly();
}
```

Fakes are deterministic, fast, and do not require `It.IsAny<>` ceremony. Use Moq only for interactions you need to verify (e.g. `SaveChangesAsync` call count).

### WebApplicationFactory for API Integration Tests
```csharp
// Tests/Integration/AssetFlowWebAppFactory.cs
public class AssetFlowWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace SQL Server with in-memory database
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<AssetFlowDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<AssetFlowDbContext>(options =>
                options.UseInMemoryDatabase("AssetFlowIntegrationTest"));

            // Seed test data
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            db.Database.EnsureCreated();
            IntegrationTestSeedData.Seed(db);
        });
    }
}
```

### InternalsVisibleTo
Expose internal members to the test project without making them public:

```xml
<!-- src/AssetFlow.Domain/AssetFlow.Domain.csproj -->
<ItemGroup>
  <InternalsVisibleTo Include="AssetFlow.Tests" />
</ItemGroup>
```

---

## Domain Model

### Entities & Fields

#### Asset
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| AssetTag | AssetTag (VO) | Unique — format `AST-00001` |
| Name | string | e.g. "Dell Latitude 5540" |
| CategoryId | Guid (FK) | → Category |
| VendorId | Guid? (FK) | → Vendor |
| SerialNumber | string? | |
| PurchaseDate | DateOnly? | |
| PurchaseCost | decimal? | |
| WarrantyExpiry | DateOnly? | |
| Status | AssetStatus (enum) | Available / Assigned / UnderMaintenance / Retired / Disposed |
| Notes | string? | |

#### AssetAssignment *(append-only audit trail)*
| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| AssetId | Guid (FK) | |
| EmployeeId | Guid (FK) | |
| AssignedByUserId | string | |
| AssignedAt | DateTimeOffset | Injected via IDateTimeProvider |
| ReturnedAt | DateTimeOffset? | null = currently active |
| ReturnedByUserId | string? | |
| IsActive | bool (computed) | ReturnedAt == null |

*(See full model in weekly documents)*

### Status Workflow
```
Available ──[Assign]──────────► Assigned
Assigned  ──[Return]──────────► Available
Available/Assigned ─[Maint]──► UnderMaintenance
UnderMaintenance ──[Complete]► Available
Available ──[Retire]──────────► Retired
Retired ────[Dispose]─────────► Disposed
```

### Business Rules
- Asset can have only one active assignment (`ReturnedAt IS NULL`)
- Asset must be Available before assignment
- Cannot retire an asset while assigned
- Maintenance sets asset to UnderMaintenance automatically
- Manager sees only direct reports' assets
- Auditor has zero write permissions

---

## Solution Architecture

```
AssetFlow/
├── src/
│   ├── AssetFlow.Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── Exceptions/
│   │   ├── ValueObjects/
│   │   └── Interfaces/
│   │       ├── Repositories/
│   │       └── IDateTimeProvider.cs
│   │
│   ├── AssetFlow.Application/
│   │   ├── DTOs/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   ├── Handlers/
│   │   └── Validators/
│   │
│   ├── AssetFlow.Infrastructure/
│   │   ├── Data/
│   │   │   ├── AssetFlowDbContext.cs
│   │   │   ├── Configurations/
│   │   │   └── Migrations/
│   │   ├── Identity/
│   │   ├── Repositories/
│   │   └── Services/
│   │       └── SystemDateTimeProvider.cs
│   │
│   └── AssetFlow.API/
│       ├── Controllers/
│       ├── Middleware/
│       ├── Extensions/
│       └── Program.cs
│
├── tests/
│   └── AssetFlow.Tests/
│       ├── Builders/              ← test data builders (AssetBuilder, etc.)
│       ├── Fakes/                 ← in-memory repository fakes
│       ├── Unit/
│       │   ├── Domain/            ← entity + value object tests (written FIRST)
│       │   ├── Application/       ← handler tests (written FIRST)
│       │   └── API/               ← controller tests (written FIRST)
│       └── Integration/
│           ├── AssetFlowWebAppFactory.cs
│           └── Controllers/       ← end-to-end HTTP tests
│
├── assetflow-ui/
│   └── src/app/
│       ├── core/
│       ├── shared/
│       ├── store/
│       └── features/
│           └── **/*.spec.ts       ← spec alongside every component
│
├── .github/workflows/
│   ├── ci.yml                     ← build + test + coverage gate
│   └── cd.yml
└── README.md
```

---

## Phase Plan (TDD Order)

### Timeline

| Phase | Name | Est. Days | TDD Focus |
|---|---|---|---|
| 0 | Foundation & Test Infrastructure | 2 | Test project, packages, builders, fakes scaffold |
| 1 | Domain Layer | 3 | Write entity tests first; Red→Green→Refactor each entity |
| 2 | Application Layer | 3 | Write handler tests first; fake repositories in place |
| 3 | Infrastructure Layer | 4 | Integration test setup; repository tests; JWT tests |
| 4 | API Layer | 3 | Write controller tests first; WebApplicationFactory |
| 5 | Angular Frontend | 8 | Spec files created before each component |
| 6 | Integration Tests & Coverage | 2 | Full HTTP integration suite; coverage gate in CI |
| 7 | CI/CD Pipeline | 1 | Coverage threshold enforced; integration tests in CI |
| 8 | README & Polish | 1 | Coverage badge; architecture diagram |
| **Total** | | **~27 days** | |

---

### Phase 0 — Foundation & Test Infrastructure

**New in TDD edition:** Test project is configured on Day 1 with all packages, fakes scaffold, and builders stub — before any production code.

- [ ] Solution + Angular scaffold (same as original plan)
- [ ] Azure resources provisioned
- [ ] **Test project NuGet packages installed:**
```bash
cd tests/AssetFlow.Tests
dotnet add package xunit
dotnet add package xunit.runner.visualstudio
dotnet add package Moq
dotnet add package FluentAssertions
dotnet add package Microsoft.EntityFrameworkCore.InMemory
dotnet add package Microsoft.AspNetCore.Mvc.Testing
```
- [ ] Create `tests/AssetFlow.Tests/Builders/` folder with empty builder stubs
- [ ] Create `tests/AssetFlow.Tests/Fakes/` folder with empty fake stubs
- [ ] Create `tests/AssetFlow.Tests/Integration/AssetFlowWebAppFactory.cs` stub
- [ ] `dotnet test` runs (zero tests, zero failures — that is the starting point)

---

### Phase 1 — Domain Layer (TDD)

**Order:** Write `AssetTagTests.cs` → implement `AssetTag.cs` → Green → Refactor.  
Repeat for every entity and value object.

- [ ] Write and pass `AssetTagTests.cs` (7 cases)
- [ ] Write and pass `AssetTests.cs` (9 cases covering all status transitions)
- [ ] Write and pass `AssetAssignmentTests.cs` (3 cases)
- [ ] Implement all enums, exceptions, value objects, entities
- [ ] Create `AssetBuilder`, `EmployeeBuilder`, `AssetAssignmentBuilder`
- [ ] Define `IDateTimeProvider` interface; inject into `AssetAssignment.Create()`

---

### Phase 2 — Application Layer (TDD)

**Order:** Write handler test with fake repos → implement handler → Green → Refactor.

- [ ] Create `FakeAssetRepository`, `FakeAssetAssignmentRepository`, `FakeUnitOfWork`
- [ ] Write `AssignAssetHandlerTests` (3 cases) → implement `AssignAssetHandler`
- [ ] Write `ReturnAssetHandlerTests` (2 cases) → implement `ReturnAssetHandler`
- [ ] Write `CreateAssetHandlerTests` (2 cases) → implement `CreateAssetHandler`
- [ ] Write remaining handler tests → implement remaining handlers
- [ ] All DTOs, commands, queries, validators

---

### Phase 3 — Infrastructure Layer

- [ ] `AssetFlowDbContext` + entity configurations + migrations
- [ ] Repository implementations (backed by integration tests using in-memory DB)
- [ ] `JwtService` with unit tests (`JwtServiceTests`)
- [ ] `SystemDateTimeProvider` registered in DI

---

### Phase 4 — API Layer (TDD)

**Order:** Write controller test → implement controller → Green → Refactor.

- [ ] `AssetFlowWebAppFactory` fully configured
- [ ] Write `AssetsControllerTests` (4 integration tests) → implement `AssetsController`
- [ ] Write `AuthControllerTests` (2 tests) → implement `AuthController`
- [ ] Write remaining controller tests → implement controllers
- [ ] Global exception middleware

---

### Phase 5 — Angular Frontend (spec-first)

- [ ] Jest configured as test runner (replaces Karma)
- [ ] Spec file created before each component
- [ ] NgRx store tests for auth and asset stores
- [ ] Component unit tests for all feature components

---

### Phase 6 — Integration Tests & Coverage

- [ ] Full HTTP integration test suite via `WebApplicationFactory`
- [ ] Coverage report generated: `dotnet test --collect:"XPlat Code Coverage"`
- [ ] Coverage threshold set at 80% for Domain + Application layers
- [ ] Coverlet + ReportGenerator for local HTML report

---

### Phase 7 — CI/CD Pipeline

```yaml
# ci.yml additions for coverage
- name: Test with coverage
  run: >
    dotnet test --collect:"XPlat Code Coverage"
    --results-directory ./coverage

- name: Check coverage threshold
  run: |
    dotnet tool install --global dotnet-coverage
    dotnet-coverage merge ./coverage/**/*.xml --output merged.xml
    # Fail if Domain + Application coverage < 80%
```

---

### Phase 8 — README & Polish

- [ ] Coverage badge from Codecov or shields.io
- [ ] Architecture diagram (Mermaid)
- [ ] Demo credentials table
- [ ] "Testing approach" section explaining TDD and testable architecture decisions

---

## API Endpoints

| Method | Route | Role | Description |
|---|---|---|---|
| POST | `/api/auth/login` | Public | JWT + refresh token |
| GET | `/api/assets` | All | Paged, filterable list |
| GET | `/api/assets/{id}` | All | Detail + history |
| POST | `/api/assets` | Admin | Create |
| PUT | `/api/assets/{id}` | Admin | Update |
| POST | `/api/assets/{id}/assign` | Admin | Assign to employee |
| POST | `/api/assets/{id}/return` | Admin | Return asset |
| GET | `/api/assignments/my` | Employee | Own assignments |
| GET | `/api/assignments/team` | Manager | Team assignments |
| GET | `/api/assignments` | Admin, Auditor | All assignments |
| POST | `/api/maintenance` | Admin | Log maintenance |
| POST | `/api/issues` | Employee | Submit issue |
| GET | `/api/dashboard/summary` | All | Role-scoped summary |

---

## Azure Resources (~$6 CAD/month)

| Resource | Tier |
|---|---|
| App Service Plan | F1 Free |
| SQL Database | Basic ~$5/mo |
| Key Vault | Standard ~$1/mo |
| Static Web App | Free |

---

## Build Sequence (TDD)

```
Phase 0 (test infrastructure + solution scaffold)
  → Phase 1 (domain tests FIRST, then entities)
    → Phase 3 partial (DbContext only — needed for migrations)
      → Phase 2 (handler tests FIRST, then handlers)
        → Phase 3 complete (repositories + JWT)
          → Phase 4 (controller tests FIRST, then controllers)
            → Phase 6 (integration test suite)
              → Phase 5 (Angular — spec files alongside components)
                → Phase 7 (CI/CD with coverage gate)
                  → Phase 8 (README + polish)
```
