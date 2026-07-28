# AssetFlow — Week 2
## Application Layer (TDD) & Infrastructure Start
**Phases covered:** Phase 2 · Phase 3 (partial — DbContext + Migrations only)
**Estimated days:** 5

---

## Goal This Week

Every use case is built test-first using in-memory fakes built in Week 1. Handler tests are written before handlers. By end of week you also have a working database schema from EF Core migrations.

## What You Will Have Built by Friday

- `FakeUnitOfWork` and all fake repositories complete
- All handler tests written and green (commands + queries)
- All handlers implemented via Red→Green→Refactor
- `AssetFlowDbContext` with Fluent API for all entities
- First migration applied — database schema live in local SQL
- Seed migration with demo data

---

## Suggested Daily Rhythm

| Day | Focus |
|---|---|
| Monday | Fakes complete + `AssignAssetHandlerTests` → `AssignAssetHandler` |
| Tuesday | `ReturnAssetHandlerTests` → handler; `CreateAssetHandlerTests` → handler |
| Wednesday | Remaining handler tests → handlers; DTOs, commands, queries |
| Thursday | DbContext + entity Fluent API configurations |
| Friday | Migrations + seed data + verify schema |

---

## ✅ Phase 2 — Application Layer (TDD)

### NuGet Packages

```bash
cd src/AssetFlow.Application
dotnet add package MediatR
dotnet add package FluentValidation
dotnet add package FluentValidation.DependencyInjectionExtensions
```

### In-Memory Fakes

Complete the fakes scaffold from Week 1. These replace Moq for handler testing — they are deterministic and behave like real repositories without a database.

```csharp
// tests/AssetFlow.Tests/Fakes/FakeAssetRepository.cs
public class FakeAssetRepository : IAssetRepository
{
    private readonly List<Asset> _store = new();

    public Task<Asset?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.Id == id));

    public Task<Asset?> GetByTagAsync(AssetTag tag, CancellationToken ct = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.AssetTag.Value == tag.Value));

    public Task<(IEnumerable<Asset> Items, int TotalCount)> GetPagedAsync(
        AssetStatus? status, Guid? categoryId, int page, int pageSize, CancellationToken ct = default)
    {
        var q = _store.AsQueryable();
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (categoryId.HasValue) q = q.Where(a => a.CategoryId == categoryId.Value);
        var total = q.Count();
        var items = q.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult(((IEnumerable<Asset>)items, total));
    }

    public Task<bool> TagExistsAsync(AssetTag tag, CancellationToken ct = default)
        => Task.FromResult(_store.Any(a => a.AssetTag.Value == tag.Value));

    public Task AddAsync(Asset asset, CancellationToken ct = default)
    {
        _store.Add(asset);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Asset asset, CancellationToken ct = default)
        => Task.CompletedTask;

    // Test helper — inspect what was saved
    public IReadOnlyList<Asset> All => _store.AsReadOnly();
}
```

```csharp
// tests/AssetFlow.Tests/Fakes/FakeAssetAssignmentRepository.cs
public class FakeAssetAssignmentRepository : IAssetAssignmentRepository
{
    private readonly List<AssetAssignment> _store = new();

    public Task<AssetAssignment?> GetActiveByAssetIdAsync(Guid assetId, CancellationToken ct = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.AssetId == assetId && a.IsActive));

    public Task<IEnumerable<AssetAssignment>> GetByAssetIdAsync(Guid assetId, CancellationToken ct = default)
        => Task.FromResult(_store.Where(a => a.AssetId == assetId).AsEnumerable());

    public Task<IEnumerable<AssetAssignment>> GetActiveByEmployeeIdAsync(Guid employeeId, CancellationToken ct = default)
        => Task.FromResult(_store.Where(a => a.EmployeeId == employeeId && a.IsActive).AsEnumerable());

    public Task AddAsync(AssetAssignment assignment, CancellationToken ct = default)
    {
        _store.Add(assignment);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(AssetAssignment assignment, CancellationToken ct = default)
        => Task.CompletedTask;

    public IReadOnlyList<AssetAssignment> All => _store.AsReadOnly();
}
```

```csharp
// tests/AssetFlow.Tests/Fakes/FakeUnitOfWork.cs
public class FakeUnitOfWork : IUnitOfWork
{
    public FakeAssetRepository Assets { get; } = new();
    public FakeAssetAssignmentRepository AssetAssignments { get; } = new();
    public FakeEmployeeRepository Employees { get; } = new();
    public FakeVendorRepository Vendors { get; } = new();
    public FakeCategoryRepository Categories { get; } = new();
    public FakeMaintenanceRecordRepository MaintenanceRecords { get; } = new();
    public FakeAssetIssueRepository AssetIssues { get; } = new();

    // Explicit interface implementations return the fake as the interface type
    IAssetRepository IUnitOfWork.Assets => Assets;
    IAssetAssignmentRepository IUnitOfWork.AssetAssignments => AssetAssignments;
    IEmployeeRepository IUnitOfWork.Employees => Employees;
    IVendorRepository IUnitOfWork.Vendors => Vendors;
    ICategoryRepository IUnitOfWork.Categories => Categories;
    IMaintenanceRecordRepository IUnitOfWork.MaintenanceRecords => MaintenanceRecords;
    IAssetIssueRepository IUnitOfWork.AssetIssues => AssetIssues;

    public int SaveChangesCallCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }

    public void Dispose() { }
}
```

- [ ] `FakeAssetRepository.cs`
- [ ] `FakeAssetAssignmentRepository.cs`
- [ ] `FakeEmployeeRepository.cs`, `FakeVendorRepository.cs`, `FakeCategoryRepository.cs`
- [ ] `FakeMaintenanceRecordRepository.cs`, `FakeAssetIssueRepository.cs`
- [ ] `FakeUnitOfWork.cs`

---

### TDD: AssignAssetHandler

**Write the tests first — all of them, all RED:**

```csharp
// tests/AssetFlow.Tests/Unit/Application/AssignAssetHandlerTests.cs
public class AssignAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private AssignAssetHandler CreateHandler() =>
        new AssignAssetHandler(_uow, _clock);

    [Fact]
    public async Task Handle_WhenAssetIsAvailable_ShouldCreateAssignmentAndSaveChanges()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid(), "admin-user", null);

        // Act
        var assignmentId = await CreateHandler().Handle(command, default);

        // Assert
        assignmentId.Should().NotBeEmpty();
        _uow.AssetAssignments.All.Should().HaveCount(1);
        _uow.SaveChangesCallCount.Should().Be(1);
        asset.Status.Should().Be(AssetStatus.Assigned);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundException()
    {
        var command = new AssignAssetCommand(Guid.NewGuid(), Guid.NewGuid(), "user", null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*not found*");
    }

    [Fact]
    public async Task Handle_WhenAssetAlreadyAssigned_ShouldThrowAndNotSave()
    {
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        // Add an active assignment to the fake
        var existing = new AssetAssignmentBuilder().ForAsset(asset.Id).Build();
        await _uow.AssetAssignments.AddAsync(existing);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid(), "user", null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetAlreadyAssignedException>();
        _uow.SaveChangesCallCount.Should().Be(0);  // no save on failure
    }

    [Fact]
    public async Task Handle_WhenAssetUnderMaintenance_ShouldThrowAssetNotAvailableException()
    {
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid(), "user", null);
        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}
```

Run `dotnet test` — **RED** (no handler or command exists yet). Now implement:

```csharp
// src/AssetFlow.Application/Handlers/AssignAssetHandler.cs
public class AssignAssetHandler : IRequestHandler<AssignAssetCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public AssignAssetHandler(IUnitOfWork uow, IDateTimeProvider clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<Guid> Handle(AssignAssetCommand request, CancellationToken ct)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, ct)
            ?? throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        var existingAssignment = await _uow.AssetAssignments
            .GetActiveByAssetIdAsync(request.AssetId, ct);

        if (existingAssignment is not null)
            throw new AssetAlreadyAssignedException(asset.AssetTag.Value);

        asset.AssignTo(request.EmployeeId);  // throws if not Available

        var assignment = AssetAssignment.Create(
            asset.Id, request.EmployeeId, request.AssignedByUserId, _clock, request.Notes);

        await _uow.AssetAssignments.AddAsync(assignment, ct);
        await _uow.Assets.UpdateAsync(asset, ct);
        await _uow.SaveChangesAsync(ct);

        return assignment.Id;
    }
}
```

Run `dotnet test` — **GREEN**. Refactor, commit.

---

### TDD: ReturnAssetHandler

**Tests first:**

```csharp
// tests/AssetFlow.Tests/Unit/Application/ReturnAssetHandlerTests.cs
public class ReturnAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    [Fact]
    public async Task Handle_WhenActiveAssignmentExists_ShouldCloseAssignmentUpdateAssetAndSave()
    {
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var assignment = new AssetAssignmentBuilder().ForAsset(asset.Id).Build();
        await _uow.AssetAssignments.AddAsync(assignment);

        var command = new ReturnAssetCommand(asset.Id, "returning-user");
        await new ReturnAssetHandler(_uow, _clock).Handle(command, default);

        assignment.IsActive.Should().BeFalse();
        assignment.ReturnedByUserId.Should().Be("returning-user");
        asset.Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenNoActiveAssignment_ShouldThrowKeyNotFoundException()
    {
        var asset = new AssetBuilder().Build(); // Available, no assignment
        await _uow.Assets.AddAsync(asset);

        var command = new ReturnAssetCommand(asset.Id, "user");
        var act = async () => await new ReturnAssetHandler(_uow, _clock).Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}
```

- [ ] Tests written (RED) → handler implemented (GREEN) → refactor → commit

---

### TDD: CreateAssetHandler

```csharp
// tests/AssetFlow.Tests/Unit/Application/CreateAssetHandlerTests.cs
public class CreateAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    [Fact]
    public async Task Handle_WithUniqueTag_ShouldAddAssetAndReturnNewId()
    {
        var dto = new CreateAssetDto("AST-00010", "New Laptop", Guid.NewGuid(),
            null, null, null, null, null, null);
        var command = new CreateAssetCommand(dto, "user-1");

        var id = await new CreateAssetHandler(_uow).Handle(command, default);

        id.Should().NotBeEmpty();
        _uow.Assets.All.Should().HaveCount(1);
        _uow.Assets.All.Single().Name.Should().Be("New Laptop");
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithDuplicateTag_ShouldThrowAndNotSave()
    {
        var existingAsset = new AssetBuilder().WithTag("AST-00010").Build();
        await _uow.Assets.AddAsync(existingAsset);

        var dto = new CreateAssetDto("AST-00010", "Another Laptop", Guid.NewGuid(),
            null, null, null, null, null, null);
        var command = new CreateAssetCommand(dto, "user-1");

        var act = async () => await new CreateAssetHandler(_uow).Handle(command, default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already in use*");
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}
```

---

### Remaining Handlers (TDD — same pattern)

For each handler, the sequence is always: write test file → RED → implement handler → GREEN → refactor.

- [ ] `CreateMaintenanceRecordHandlerTests` → `CreateMaintenanceRecordHandler`
  - `Handle_ValidCommand_ShouldSetAssetToUnderMaintenance`
  - `Handle_AssetNotFound_ShouldThrow`
- [ ] `CompleteMaintenanceHandlerTests` → `CompleteMaintenanceHandler`
  - `Handle_WhenInProgress_ShouldCompleteAndSetAssetAvailable`
  - `Handle_WhenAlreadyCompleted_ShouldThrow`
- [ ] `CreateAssetIssueHandlerTests` → `CreateAssetIssueHandler`
  - `Handle_ValidCommand_ShouldCreateIssue`
- [ ] `UpdateIssueStatusHandlerTests` → `UpdateIssueStatusHandler`
  - `Handle_StartProgress_ShouldUpdateStatus`
  - `Handle_Resolve_ShouldRequireResolutionText`
- [ ] `CreateVendorHandlerTests` → `CreateVendorHandler`
- [ ] `CreateEmployeeHandlerTests` → `CreateEmployeeHandler`

---

### DTOs, Commands, Queries

These have no behaviour to test — create them alongside the handler tests that reference them.

- [ ] All request DTOs (CreateAssetDto, AssignAssetDto, etc.)
- [ ] All response DTOs (AssetDto, AssetDetailDto, AssetAssignmentDto, etc.)
- [ ] All command records (CreateAssetCommand, AssignAssetCommand, etc.)
- [ ] All query records (GetAssetByIdQuery, GetAssetsQuery, etc.)
- [ ] `PagedResultDto<T>`
- [ ] `DashboardSummaryDto`

### FluentValidation Validators

Validators have logic — test them too:

```csharp
// tests/AssetFlow.Tests/Unit/Application/CreateAssetValidatorTests.cs
public class CreateAssetValidatorTests
{
    private readonly CreateAssetValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldPass()
    {
        var cmd = new CreateAssetCommand(
            new CreateAssetDto("AST-00001", "Laptop", Guid.NewGuid(),
                null, null, null, null, null, null), "user");
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]           // empty name
    [InlineData("  ")]         // whitespace name
    public void Validate_WithEmptyName_ShouldFailWithMessage(string name)
    {
        var cmd = new CreateAssetCommand(
            new CreateAssetDto("AST-00001", name, Guid.NewGuid(),
                null, null, null, null, null, null), "user");
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains("Name"));
    }

    [Fact]
    public void Validate_WithInvalidTagFormat_ShouldFailWithMessage()
    {
        var cmd = new CreateAssetCommand(
            new CreateAssetDto("BADTAG", "Laptop", Guid.NewGuid(),
                null, null, null, null, null, null), "user");
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
    }
}
```

- [ ] `CreateAssetValidator` + tests
- [ ] `AssignAssetValidator` + tests
- [ ] `CreateMaintenanceRecordValidator` + tests
- [ ] `CreateAssetIssueValidator` + tests

### DI Registration Helper

```csharp
// src/AssetFlow.Application/ApplicationServiceExtensions.cs
public static IServiceCollection AddApplicationServices(this IServiceCollection services)
{
    services.AddMediatR(cfg =>
        cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
    services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

    // Add validation pipeline behaviour
    services.AddTransient(typeof(IPipelineBehavior<,>),
        typeof(ValidationPipelineBehavior<,>));

    return services;
}
```

Add a `ValidationPipelineBehavior<TRequest, TResponse>` that runs FluentValidation before every handler and throws `ValidationException` on failure — this means handlers never receive invalid input.

---

## ✅ Phase 3 (Partial) — DbContext & Migrations

### Why Partial Now?

`dotnet ef migrations add` requires the Infrastructure project to compile with a DbContext. Build just enough to run migrations before finishing the repositories (which come in Week 3).

### NuGet Packages

```bash
cd src/AssetFlow.Infrastructure
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore

cd src/AssetFlow.API
dotnet add package Microsoft.EntityFrameworkCore.Design

dotnet tool install --global dotnet-ef
```

### ApplicationUser

```csharp
// src/AssetFlow.Infrastructure/Identity/ApplicationUser.cs
public class ApplicationUser : IdentityUser
{
    public Guid? EmployeeId { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
}
```

### DbContext

```csharp
// src/AssetFlow.Infrastructure/Data/AssetFlowDbContext.cs
public class AssetFlowDbContext : IdentityDbContext<ApplicationUser>
{
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<AssetIssue> AssetIssues => Set<AssetIssue>();

    public AssetFlowDbContext(DbContextOptions<AssetFlowDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
```

### Entity Configurations (Fluent API — one file per entity)

- [ ] `AssetConfiguration.cs` — `OwnsOne` for AssetTag, `HasConversion<string>` for Status enum, FK restrictions
- [ ] `AssetAssignmentConfiguration.cs` — compound index on `(AssetId, ReturnedAt)`
- [ ] `EmployeeConfiguration.cs` — `OwnsOne` for EmployeeNumber; self-ref FK with `DeleteBehavior.NoAction`
- [ ] `VendorConfiguration.cs`, `CategoryConfiguration.cs`, `DepartmentConfiguration.cs`
- [ ] `MaintenanceRecordConfiguration.cs`, `AssetIssueConfiguration.cs`

### Run Migrations

```bash
dotnet ef migrations add InitialCreate \
    --project src/AssetFlow.Infrastructure \
    --startup-project src/AssetFlow.API \
    --output-dir Data/Migrations

dotnet ef migrations add SeedReferenceData \
    --project src/AssetFlow.Infrastructure \
    --startup-project src/AssetFlow.API \
    --output-dir Data/Migrations

dotnet ef database update \
    --project src/AssetFlow.Infrastructure \
    --startup-project src/AssetFlow.API
```

Seed data: 4 categories, 2 vendors, 2 departments, 4 ApplicationUsers (one per role), 4 Employees, 5 Assets, 2 active Assignments.

---

### Week 2 Wrap-Up Checklist

- [ ] `dotnet test` green — 30+ tests passing across domain + application layers
- [ ] Every handler has at least 2 tests: the happy path and one failure path
- [ ] `SaveChangesCallCount` is asserted to be 0 on every failure path (no accidental saves)
- [ ] No handler references `DateTimeOffset.UtcNow` directly — all use `IDateTimeProvider`
- [ ] Database schema visible and correct in SSMS/Azure Data Studio
- [ ] Feature branch merged to `develop` via PR

---

## Common TDD Gotchas This Week

**Test the failure path explicitly.** The most common TDD mistake is only testing happy paths. Every handler should have at least one test asserting that `SaveChangesAsync` is NOT called when a domain exception is thrown. `FakeUnitOfWork.SaveChangesCallCount` makes this trivial.

**Fakes vs Moq:** Use fakes (the ones you wrote) for repository state. Use Moq only when you need to verify an interaction count — such as confirming `SaveChangesAsync` is called exactly once. Mixing both in the same test class is fine.

**Validators test independently.** `FluentValidation` validators are plain classes — test them directly using `_validator.Validate(command)`, not through the handler. This keeps handler tests focused on business logic.

**`FakeUnitOfWork` is shared across the test class.** Each test method within a class gets a fresh `FakeUnitOfWork` because it is declared as a field with `= new()`. If two tests share state you will get interference — keep the fake as a field, not a static.
