using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Repositories;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// Integration tests for the EF Core UnitOfWork + repository implementations.
/// Uses <see cref="CosmosDbContextFixture"/> (P0.0.8) so the tests run
/// against the actual runtime (Cosmos emulator) and fall back to SQLite
/// when the emulator isn't available.
/// </summary>
public class EfRepositoryTests : IClassFixture<CosmosDbContextFixture>
{
    // Bug #0.0.7 (resolved): GetCountByStatusAsync was rewritten to issue one
    // Count query per AssetStatus enum value, awaited in parallel, instead of
    // GroupBy + Count (which the Cosmos EF provider doesn't translate
    // reliably across partitions). See AssetRepository.GetCountByStatusAsync
    // for the full rationale.

    private readonly CosmosDbContextFixture _fixture;

    public EfRepositoryTests(CosmosDbContextFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AssignAssetHandler_PersistsAssignmentThroughEf()
    {
        Guid categoryId, assetId, employeeId;

        // Seed
        await using (var seedCtx = _fixture.CreateContext())
        {
            var category = Category.Create("EF Test Category", "for tests");
            seedCtx.Categories.Add(category);
            await seedCtx.SaveChangesAsync();
            categoryId = category.Id;

            var asset = Asset.Create(AssetTag.Create("AST-90001"), "EF Laptop", null, categoryId);
            seedCtx.Assets.Add(asset);
            await seedCtx.SaveChangesAsync();
            assetId = asset.Id;

            var employee = Employee.Create(
                "Jane",
                "Doe",
                "jane@example.com",
                EmployeeNumber.Create("EMP-90001"));
            seedCtx.Employees.Add(employee);
            await seedCtx.SaveChangesAsync();
            employeeId = employee.Id;
        }

        // Act — use the real handler against the real UnitOfWork.
        var uow = CreateUnitOfWork();
        var handler = new AssignAssetHandler(uow, new FakeDateTimeProvider(), new FakeUserContext());
        var assignmentId = await handler.Handle(
            new AssignAssetCommand(assetId, employeeId),
            default);

        // Assert — the assignment row exists in the database.
        assignmentId.Should().NotBeEmpty();
        await using var verifyCtx = _fixture.CreateContext();
        var saved = await verifyCtx.AssetAssignments.FindAsync(assignmentId);
        saved.Should().NotBeNull();
        saved!.AssetId.Should().Be(assetId);
        saved.EmployeeId.Should().Be(employeeId);
        saved.IsActive.Should().BeTrue();

        var savedAsset = await verifyCtx.Assets.FindAsync(assetId);
        savedAsset!.Status.Should().Be(AssetStatus.Assigned);
        savedAsset.AssignedToEmployeeId.Should().Be(employeeId);
    }

    [Fact]
    public async Task GetAssetByIdHandler_ReturnsAssetDetail()
    {
        Guid assetId;
        await using (var seedCtx = _fixture.CreateContext())
        {
            var category = Category.Create("GetById Cat", "for tests");
            seedCtx.Categories.Add(category);
            await seedCtx.SaveChangesAsync();

            var asset = Asset.Create(
                AssetTag.Create("AST-90002"),
                "GetById Laptop",
                vendorId: null,
                categoryId: category.Id);
            seedCtx.Assets.Add(asset);
            await seedCtx.SaveChangesAsync();
            assetId = asset.Id;
        }

        var handler = new GetAssetByIdHandler(CreateUnitOfWork());
        var dto = await handler.Handle(new GetAssetByIdQuery(assetId), default);

        dto.Should().NotBeNull();
        dto!.Name.Should().Be("GetById Laptop");
        dto.Tag.Should().Be("AST-90002");
    }

    [Fact]
    public async Task GetAssetByIdHandler_ReturnsNullWhenAssetMissing()
    {
        var handler = new GetAssetByIdHandler(CreateUnitOfWork());
        var dto = await handler.Handle(new GetAssetByIdQuery(Guid.NewGuid()), default);
        dto.Should().BeNull();
    }

    [Fact]
    public async Task TagExistsAsync_AfterCreateAssetHandler_FindsTheNewAsset()
    {
        Guid categoryId;
        await using (var seedCtx = _fixture.CreateContext())
        {
            var category = Category.Create("TagExists Cat", "for tests");
            seedCtx.Categories.Add(category);
            await seedCtx.SaveChangesAsync();
            categoryId = category.Id;
        }

        var uow = CreateUnitOfWork();
        var handler = new CreateAssetHandler(uow);
        var dto = new CreateAssetDto(
            "AST-90003", "TagExists Laptop", categoryId,
            VendorId: null, SerialNumber: null, Model: null,
            Description: null,
            PurchaseDate: null, PurchaseCost: null,
            WarrantyExpiry: null, Notes: null);
        var command = new CreateAssetCommand(dto);
        var newId = await handler.Handle(command, default);
        newId.Should().NotBeEmpty();

        var check = await uow.Assets.TagExistsAsync(AssetTag.Create("AST-90003"));
        check.Should().BeTrue();
    }

    [Fact]
    public async Task GetAssetsHandler_FiltersViaRepo()
    {
        await using var seedCtx = _fixture.CreateContext();

        var category = Category.Create("Filter Cat", "for tests");
        seedCtx.Categories.Add(category);
        await seedCtx.SaveChangesAsync();

        var available1 = Asset.Create(AssetTag.Create("AST-90101"), "A1", null, category.Id);
        var available2 = Asset.Create(AssetTag.Create("AST-90102"), "A2", null, category.Id);
        var toAssign = Asset.Create(AssetTag.Create("AST-90103"), "A3", null, category.Id);
        toAssign.AssignTo(Guid.NewGuid());
        seedCtx.Assets.Add(available1);
        seedCtx.Assets.Add(available2);
        seedCtx.Assets.Add(toAssign);
        await seedCtx.SaveChangesAsync();

        var handler = new GetAssetsHandler(CreateUnitOfWork());
        var result = await handler.Handle(
            new GetAssetsQuery(AssetStatus.Available, null, 1, 50),
            default);

        result.TotalCount.Should().BeGreaterThanOrEqualTo(2);
        result.Items.Should().OnlyContain(a => a.Status == AssetStatus.Available);
    }

    [Fact]
    public async Task GetDashboardSummaryHandler_AggregatesViaRepo()
    {
        // P0.0.7: GetCountByStatusAsync was rewritten to avoid GroupBy
        // (which the Cosmos EF provider doesn't translate reliably across
        // partitions). The new implementation issues one Count query per
        // AssetStatus enum value, awaited in parallel. This test asserts
        // the rewrite produces the correct per-status aggregation on
        // whatever backend the fixture selected (Cosmos emulator or
        // SQLite fallback).
        await using var seedCtx = _fixture.CreateContext();

        var category = Category.Create("Dashboard Cat", "for tests");
        seedCtx.Categories.Add(category);

        // P2.3: AssetIssue.ReportedByEmployeeId is an FK to Employee.
        // Seed a real employee row so the SQLite-backed FK constraint
        // (and the Cosmos document presence) is satisfied. On Cosmos
        // this is a no-op document-shape check, on SQLite this is a
        // hard constraint.
        var reporter = Employee.Create(
            "Dashboard",
            "Reporter",
            "dashboard-reporter@example.com",
            Domain.ValueObjects.EmployeeNumber.Create("EMP-90200"));
        seedCtx.Employees.Add(reporter);
        await seedCtx.SaveChangesAsync();

        var available = Asset.Create(AssetTag.Create("AST-90201"), "Avail", null, category.Id);
        var assigned = Asset.Create(AssetTag.Create("AST-90202"), "Assigned", null, category.Id);
        assigned.AssignTo(Guid.NewGuid());
        seedCtx.Assets.Add(available);
        seedCtx.Assets.Add(assigned);
        await seedCtx.SaveChangesAsync();

        seedCtx.AssetIssues.Add(AssetIssue.Create(
            available.Id,
            reporter.Id,
            "Test issue",
            "Test issue",
            Domain.Enums.IssuePriority.Medium,
            new FakeDateTimeProvider()));
        await seedCtx.SaveChangesAsync();

        var handler = new GetDashboardSummaryHandler(CreateUnitOfWork());
        var summary = await handler.Handle(new GetDashboardSummaryQuery(), default);

        summary.AvailableAssets.Should().BeGreaterThanOrEqualTo(1);
        summary.AssignedAssets.Should().BeGreaterThanOrEqualTo(1);
        summary.ActiveIssues.Should().BeGreaterThanOrEqualTo(1);
    }

    private IUnitOfWork CreateUnitOfWork()
    {
        // Wrap a fresh context so the test's reads reflect what the
        // handler actually wrote (they share the change tracker).
        var ctx = _fixture.CreateContext();
        return new UnitOfWork(ctx);
    }
}
