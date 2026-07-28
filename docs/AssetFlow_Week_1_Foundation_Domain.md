# AssetFlow — Week 1
## Foundation, Test Infrastructure & Domain Layer (TDD)
**Phases covered:** Phase 0 · Phase 1
**Estimated days:** 5

---

## Goal This Week

Stand up the solution structure and — critically — configure the entire test project on Day 1 before writing a single entity. Every domain entity is built using Red → Green → Refactor: write a failing test first, write the minimum code to pass it, then clean up.

## What You Will Have Built by Friday

- Solution scaffolded with all 5 projects and dependency direction enforced
- Test project fully configured with xUnit, Moq, FluentAssertions, all packages
- `IDateTimeProvider` interface for deterministic time in tests
- Test data builders: `AssetBuilder`, `EmployeeBuilder`, `AssetAssignmentBuilder`
- In-memory fake repository stubs
- All domain entities, value objects, enums, and exceptions — each driven by tests
- `dotnet test` green with 20+ passing domain tests

---

## Suggested Daily Rhythm

| Day | Focus |
|---|---|
| Monday | Phase 0 — Solution + Angular scaffold + Azure + test project setup |
| Tuesday | Phase 1 TDD — `AssetTag` + `AssetTagTests` (Red→Green→Refactor) |
| Wednesday | Phase 1 TDD — `Asset` + `AssetTests` (all status transitions) |
| Thursday | Phase 1 TDD — `AssetAssignment` + remaining entities |
| Friday | Repository interfaces + builders + fakes scaffold + review |

---

## ✅ Phase 0 — Foundation & Setup

### Solution Setup

```bash
dotnet new sln -n AssetFlow
dotnet new classlib -n AssetFlow.Domain         -o src/AssetFlow.Domain
dotnet new classlib -n AssetFlow.Application    -o src/AssetFlow.Application
dotnet new classlib -n AssetFlow.Infrastructure -o src/AssetFlow.Infrastructure
dotnet new webapi   -n AssetFlow.API            -o src/AssetFlow.API
dotnet new xunit    -n AssetFlow.Tests          -o tests/AssetFlow.Tests

dotnet sln add src/AssetFlow.Domain src/AssetFlow.Application \
               src/AssetFlow.Infrastructure src/AssetFlow.API \
               tests/AssetFlow.Tests

# Enforce Clean Architecture dependency direction
dotnet add src/AssetFlow.Application    reference src/AssetFlow.Domain
dotnet add src/AssetFlow.Infrastructure reference src/AssetFlow.Application
dotnet add src/AssetFlow.API            reference src/AssetFlow.Infrastructure
dotnet add tests/AssetFlow.Tests        reference src/AssetFlow.Application
dotnet add tests/AssetFlow.Tests        reference src/AssetFlow.Domain
```

### Test Project Configuration ← Do This Before Any Production Code

```bash
cd tests/AssetFlow.Tests
dotnet add package xunit
dotnet add package xunit.runner.visualstudio
dotnet add package Moq
dotnet add package FluentAssertions
dotnet add package Microsoft.EntityFrameworkCore.InMemory
dotnet add package Microsoft.AspNetCore.Mvc.Testing
dotnet add package coverlet.collector
```

Create the test folder structure:
```bash
mkdir -p tests/AssetFlow.Tests/Builders
mkdir -p tests/AssetFlow.Tests/Fakes
mkdir -p tests/AssetFlow.Tests/Unit/Domain
mkdir -p tests/AssetFlow.Tests/Unit/Application
mkdir -p tests/AssetFlow.Tests/Unit/API
mkdir -p tests/AssetFlow.Tests/Integration/Controllers
```

- [ ] Verify `dotnet test` runs with zero tests and zero failures — this is your baseline

### IDateTimeProvider — Testable Time

Create this interface in the Domain project **before** any entity. Any entity that records a timestamp injects this — never calls `DateTimeOffset.UtcNow` directly.

```csharp
// src/AssetFlow.Domain/Interfaces/IDateTimeProvider.cs
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
```

```csharp
// tests/AssetFlow.Tests/Fakes/FakeDateTimeProvider.cs
public class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } =
        new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);

    public void AdvanceBy(TimeSpan duration) => UtcNow = UtcNow.Add(duration);
    public void SetTo(DateTimeOffset value) => UtcNow = value;
}
```

### GitHub Repository

- [ ] Create public repo: `assetflow` (MIT license, .gitignore: Visual Studio)
- [ ] Branch strategy: `main` (protected) → `develop` → `feature/phase-N-*`
- [ ] Add a placeholder README: app name + "In Development" + tech badges

### Angular Setup

```bash
ng new assetflow-ui --routing --style=scss --standalone
cd assetflow-ui
ng add @ngrx/store @ngrx/effects @ngrx/entity @ngrx/store-devtools
ng add @angular/material
npm install chart.js ng2-charts

# Replace Karma with Jest (better TDD experience — faster, no browser needed)
npm uninstall karma karma-chrome-launcher karma-coverage karma-jasmine karma-jasmine-html-reporter
npm install --save-dev jest @types/jest jest-preset-angular
```

Add `jest.config.js`:
```javascript
module.exports = {
  preset: 'jest-preset-angular',
  setupFilesAfterFramework: ['<rootDir>/setup-jest.ts'],
  testPathPattern: '.*\\.spec\\.ts$',
  collectCoverageFrom: ['src/app/**/*.ts', '!src/app/**/*.module.ts']
};
```

### Azure Resources

- [ ] Resource Group: `rg-assetflow-prod` (Canada Central)
- [ ] App Service Plan: `asp-assetflow` (F1 Free, .NET 8, Windows)
- [ ] App Service: `assetflow-api`
- [ ] SQL Server + Database: `assetflow-db` (Basic ~$5 CAD/mo)
- [ ] Key Vault: `kv-assetflow` (Standard)
- [ ] Store SQL connection string + JWT key as Key Vault secrets

---

## ✅ Phase 1 — Domain Layer (TDD)

**The rule:** no production file is created until a failing test exists for it.

### TDD Cycle (repeat for every entity)

```
1. Create the test file in tests/AssetFlow.Tests/Unit/Domain/
2. Write the first failing test — dotnet test shows RED
3. Create the minimum production code to pass — dotnet test shows GREEN
4. Refactor (rename, extract, clean) — dotnet test stays GREEN
5. Add the next failing test and repeat
```

---

### Step 1 — AssetTag Value Object (TDD)

**Write the test first:**

```csharp
// tests/AssetFlow.Tests/Unit/Domain/AssetTagTests.cs
public class AssetTagTests
{
    [Theory]
    [InlineData("AST-00001")]
    [InlineData("AST-99999")]
    [InlineData("AST-10000")]
    public void Create_WithValidFormat_ShouldSucceed(string value)
    {
        var tag = AssetTag.Create(value);
        tag.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("AST-1")]        // too short
    [InlineData("ASSET-00001")]  // wrong prefix
    [InlineData("ast-00001")]    // lowercase
    [InlineData("")]             // empty
    [InlineData("AST-ABCDE")]    // letters not digits
    public void Create_WithInvalidFormat_ShouldThrowArgumentException(string value)
    {
        var act = () => AssetTag.Create(value);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TwoTagsWithSameValue_ShouldBeEqual()
    {
        var tag1 = AssetTag.Create("AST-00001");
        var tag2 = AssetTag.Create("AST-00001");
        tag1.Should().Be(tag2);  // record equality
    }
}
```

Run `dotnet test` — **RED** (AssetTag doesn't exist yet). Now create it:

```csharp
// src/AssetFlow.Domain/ValueObjects/AssetTag.cs
public record AssetTag
{
    public string Value { get; }

    private AssetTag(string value) => Value = value;

    public static AssetTag Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Asset tag cannot be empty.", nameof(value));

        if (!Regex.IsMatch(value, @"^AST-\d{5}$"))
            throw new ArgumentException(
                $"Asset tag '{value}' must match format AST-XXXXX (e.g. AST-00001).",
                nameof(value));

        return new AssetTag(value);
    }

    public override string ToString() => Value;
}
```

Run `dotnet test` — **GREEN**. Refactor if needed. Commit.

- [ ] `AssetTagTests.cs` written and passing (8 cases)
- [ ] `EmployeeNumber` value object driven by its own tests (same pattern)

---

### Step 2 — Asset Entity (TDD)

**Write all test cases first — they define the complete spec for Asset:**

```csharp
// tests/AssetFlow.Tests/Unit/Domain/AssetTests.cs
public class AssetTests
{
    // Helper — build a valid available asset
    private static Asset CreateAvailableAsset(string tag = "AST-00001") =>
        Asset.Create(AssetTag.Create(tag), "Test Laptop", Guid.NewGuid());

    // --- AssignTo ---

    [Fact]
    public void AssignTo_WhenAvailable_ShouldSetStatusToAssigned()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        asset.Status.Should().Be(AssetStatus.Assigned);
    }

    [Fact]
    public void AssignTo_WhenAlreadyAssigned_ShouldThrowAssetAlreadyAssignedException()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        var act = () => asset.AssignTo(Guid.NewGuid());
        act.Should().Throw<AssetAlreadyAssignedException>();
    }

    [Fact]
    public void AssignTo_WhenUnderMaintenance_ShouldThrowAssetNotAvailableException()
    {
        var asset = CreateAvailableAsset();
        asset.SendToMaintenance();
        var act = () => asset.AssignTo(Guid.NewGuid());
        act.Should().Throw<AssetNotAvailableException>();
    }

    // --- Return ---

    [Fact]
    public void Return_WhenAssigned_ShouldSetStatusToAvailable()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        asset.Return();
        asset.Status.Should().Be(AssetStatus.Available);
    }

    [Fact]
    public void Return_WhenNotAssigned_ShouldThrowInvalidStatusTransitionException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.Return();
        act.Should().Throw<InvalidStatusTransitionException>();
    }

    // --- Retire ---

    [Fact]
    public void Retire_WhenAvailable_ShouldSetStatusToRetired()
    {
        var asset = CreateAvailableAsset();
        asset.Retire();
        asset.Status.Should().Be(AssetStatus.Retired);
    }

    [Fact]
    public void Retire_WhenAssigned_ShouldThrowAssetCurrentlyAssignedException()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        var act = () => asset.Retire();
        act.Should().Throw<AssetCurrentlyAssignedException>();
    }

    [Fact]
    public void Retire_WhenUnderMaintenance_ShouldThrowInvalidStatusTransitionException()
    {
        var asset = CreateAvailableAsset();
        asset.SendToMaintenance();
        var act = () => asset.Retire();
        act.Should().Throw<InvalidStatusTransitionException>();
    }

    // --- Dispose ---

    [Fact]
    public void Dispose_WhenRetired_ShouldSetStatusToDisposed()
    {
        var asset = CreateAvailableAsset();
        asset.Retire();
        asset.Dispose();
        asset.Status.Should().Be(AssetStatus.Disposed);
    }

    [Fact]
    public void Dispose_WhenNotRetired_ShouldThrowInvalidStatusTransitionException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.Dispose();
        act.Should().Throw<InvalidStatusTransitionException>();
    }
}
```

Run `dotnet test` — **RED** (9 failing). Now implement `Asset.cs` to pass each one. Work test by test:

- [ ] `Asset.cs` implemented with all status transition methods, each driven by a failing test
- [ ] All 10 `AssetTests` passing

---

### Step 3 — AssetAssignment Entity (TDD)

```csharp
// tests/AssetFlow.Tests/Unit/Domain/AssetAssignmentTests.cs
public class AssetAssignmentTests
{
    private readonly FakeDateTimeProvider _clock = new();

    [Fact]
    public void Create_ShouldBeActive_WithAssignedAtFromDateTimeProvider()
    {
        var assignment = AssetAssignment.Create(
            Guid.NewGuid(), Guid.NewGuid(), "user-1", _clock);

        assignment.IsActive.Should().BeTrue();
        assignment.AssignedAt.Should().Be(_clock.UtcNow);
        assignment.ReturnedAt.Should().BeNull();
    }

    [Fact]
    public void Close_WhenActive_ShouldSetReturnedAtAndBeInactive()
    {
        var assignment = AssetAssignment.Create(
            Guid.NewGuid(), Guid.NewGuid(), "user-1", _clock);

        _clock.AdvanceBy(TimeSpan.FromDays(30));
        assignment.Close("user-2", _clock);

        assignment.IsActive.Should().BeFalse();
        assignment.ReturnedAt.Should().Be(_clock.UtcNow);
        assignment.ReturnedByUserId.Should().Be("user-2");
    }

    [Fact]
    public void Close_WhenAlreadyClosed_ShouldThrowInvalidOperationException()
    {
        var assignment = AssetAssignment.Create(
            Guid.NewGuid(), Guid.NewGuid(), "user-1", _clock);
        assignment.Close("user-2", _clock);

        var act = () => assignment.Close("user-3", _clock);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already closed*");
    }
}
```

Note how `FakeDateTimeProvider` lets you assert exact timestamps and advance time in tests.

- [ ] `AssetAssignment.cs` implemented with `IDateTimeProvider` injected into `Create()` and `Close()`
- [ ] 3 `AssetAssignmentTests` passing

---

### Step 4 — Remaining Entities (TDD)

For each remaining entity, write the tests first, then implement:

- [ ] **`CategoryTests.cs`** → `Category.cs` (Create, Deactivate — 2 cases)
- [ ] **`VendorTests.cs`** → `Vendor.cs` (Create with valid/invalid data — 3 cases)
- [ ] **`EmployeeTests.cs`** → `Employee.cs` (Create, Deactivate — 2 cases)
- [ ] **`MaintenanceRecordTests.cs`** → `MaintenanceRecord.cs` (Complete, Cancel, invalid transitions — 4 cases)
- [ ] **`AssetIssueTests.cs`** → `AssetIssue.cs` (status transitions — 4 cases)

---

### Step 5 — Repository Interfaces

No tests needed for interfaces — they are contracts, not behaviour. Define them now so handler tests (Week 2) can depend on them.

- [ ] `IAssetRepository.cs` — GetById, GetByTag, GetPaged, TagExists, Add, Update
- [ ] `IAssetAssignmentRepository.cs` — GetActiveByAssetId, GetByAssetId, GetActiveByEmployeeId, Add, Update
- [ ] `IEmployeeRepository.cs`, `IVendorRepository.cs`, `ICategoryRepository.cs`
- [ ] `IMaintenanceRecordRepository.cs`, `IAssetIssueRepository.cs`
- [ ] `IUnitOfWork.cs` — exposes all repositories + SaveChangesAsync

---

### Step 6 — Test Data Builders

Build these now so every future test uses them instead of raw constructors:

```csharp
// tests/AssetFlow.Tests/Builders/AssetBuilder.cs
public class AssetBuilder
{
    private string _tag = "AST-00001";
    private string _name = "Test Laptop";
    private Guid _categoryId = Guid.NewGuid();
    private Guid? _vendorId = null;

    public AssetBuilder WithTag(string tag) { _tag = tag; return this; }
    public AssetBuilder WithName(string name) { _name = name; return this; }
    public AssetBuilder InCategory(Guid id) { _categoryId = id; return this; }

    public Asset Build() =>
        Asset.Create(AssetTag.Create(_tag), _name, _categoryId, _vendorId);

    public Asset BuildAssigned()
    {
        var asset = Build();
        asset.AssignTo(Guid.NewGuid());
        return asset;
    }

    public Asset BuildRetired()
    {
        var asset = Build();
        asset.Retire();
        return asset;
    }
}
```

```csharp
// tests/AssetFlow.Tests/Builders/AssetAssignmentBuilder.cs
public class AssetAssignmentBuilder
{
    private Guid _assetId = Guid.NewGuid();
    private Guid _employeeId = Guid.NewGuid();
    private string _assignedBy = "test-user";
    private readonly FakeDateTimeProvider _clock = new();

    public AssetAssignmentBuilder ForAsset(Guid id) { _assetId = id; return this; }
    public AssetAssignmentBuilder ForEmployee(Guid id) { _employeeId = id; return this; }

    public AssetAssignment Build() =>
        AssetAssignment.Create(_assetId, _employeeId, _assignedBy, _clock);

    public AssetAssignment BuildClosed()
    {
        var a = Build();
        a.Close("return-user", _clock);
        return a;
    }
}
```

- [ ] `AssetBuilder.cs`
- [ ] `AssetAssignmentBuilder.cs`
- [ ] `EmployeeBuilder.cs`
- [ ] `VendorBuilder.cs`

---

### Week 1 Wrap-Up Checklist

- [ ] `dotnet test` green — 20+ domain tests passing, zero failures
- [ ] Every entity method is driven by at least one test
- [ ] Every test name is a plain sentence: `Retire_WhenAssigned_ShouldThrow...`
- [ ] `IDateTimeProvider` used in `AssetAssignment` — no `DateTimeOffset.UtcNow` calls in domain code
- [ ] No EF Core `using` statements anywhere in the Domain project
- [ ] Builders exist for all aggregate roots
- [ ] Feature branch merged to `develop` via PR

---

## Common TDD Gotchas This Week

**Write one failing test at a time.** It is tempting to write all 10 `AssetTests` at once before implementing anything. Resist — work test by test so the Red→Green loop stays tight and you feel the design feedback.

**Value objects and EF Core:** Your `AssetTag` record will need `OwnsOne()` Fluent API config in Phase 3 (Week 2). Write the domain type cleanly now — EF Core mapping comes later and doesn't touch the domain class.

**Private setters, not `init`:** Entity properties should use `private set`. EF Core's change tracker materialises entities by setting properties after construction; `init` blocks that.

**Don't test getters.** A test that only asserts `asset.Status == AssetStatus.Available` after `new Asset(...)` tests nothing meaningful. Every test should invoke a *behaviour* and assert an *observable outcome*.
