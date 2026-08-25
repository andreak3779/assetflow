using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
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
/// Each test gets a fresh <see cref="AssetFlowDbContext"/> via the shared
/// <see cref="DbContextFixture"/>; the UnitOfWork wraps that context.
/// </summary>
///
/// <remarks>
/// P0.0.2: The domain DbContext pivoted from SQLite to Azure Cosmos DB (emulator).
/// All tests in this class are skipped pending <c>CosmosDbContextFixture</c> (P0.0.8).
/// </remarks>
public class EfRepositoryTests : IClassFixture<DbContextFixture>
{
    private readonly DbContextFixture _fixture;

    public EfRepositoryTests(DbContextFixture fixture) => _fixture = fixture;

    private IUnitOfWork CreateUnitOfWork()
    {
        var options = new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseSqlite($"Data Source={_fixture.DbPath}")
            .Options;
        return new UnitOfWork(new AssetFlowDbContext(options));
    }

    [Fact(Skip = "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.")]
    public async Task AssignAssetHandler_PersistsAssignmentThroughEf()
    {
        // Seed: category (required FK) + asset + employee
        Guid categoryId, assetId, employeeId;
        await using (var ctx = _fixture.CreateContext())
        {
            var category = Category.Create("EF Test Category", "for tests");
            ctx.Categories.Add(category);
            await ctx.SaveChangesAsync();
            categoryId = category.Id;

            var asset = Asset.Create(AssetTag.Create("AST-90001"), "EF Laptop", null, categoryId);
            ctx.Assets.Add(asset);
            await ctx.SaveChangesAsync();
            assetId = asset.Id;

            var employee = Employee.Create("Jane", "Doe", "jane@example.com", AssetFlow.Domain.ValueObjects.EmployeeNumber.Create("EMP-90001"));
            ctx.Employees.Add(employee);
            await ctx.SaveChangesAsync();
            employeeId = employee.EmployeeID;
        }

        // Act: use the real AssignAssetHandler against the EF-backed IUnitOfWork
        var uow = CreateUnitOfWork();
        var handler = new AssignAssetHandler(uow, new FakeDateTimeProvider());
        var assignmentId = await handler.Handle(
            new AssignAssetCommand(assetId, employeeId, "user-1"),
            default);

        // Assert: assignment exists in the DB
        assignmentId.Should().NotBeEmpty();
        await using var verifyCtx = _fixture.CreateContext();
        var saved = await verifyCtx.AssetAssignments.FindAsync(assignmentId);
        saved.Should().NotBeNull();
        saved!.AssetId.Should().Be(assetId);
        saved.EmployeeId.Should().Be(employeeId);

        var savedAsset = await verifyCtx.Assets.FindAsync(assetId);
        savedAsset!.Status.Should().Be(AssetStatus.Assigned);
    }

    [Fact(Skip = "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.")]
    public async Task GetAssetByIdHandler_ReturnsAssetDetail()
    {
        Guid categoryId, assetId;
        await using (var ctx = _fixture.CreateContext())
        {
            var category = Category.Create("GetById Cat", "for tests");
            ctx.Categories.Add(category);
            await ctx.SaveChangesAsync();
            categoryId = category.Id;

            var asset = Asset.Create(AssetTag.Create("AST-90002"), "GetById Laptop", null, categoryId);
            ctx.Assets.Add(asset);
            await ctx.SaveChangesAsync();
            assetId = asset.Id;
        }

        var handler = new GetAssetByIdHandler(CreateUnitOfWork());
        var dto = await handler.Handle(new GetAssetByIdQuery(assetId), default);

        dto.Should().NotBeNull();
        dto!.Name.Should().Be("GetById Laptop");
        dto.Tag.Should().Be("AST-90002");
    }

    [Fact(Skip = "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.")]
    public async Task GetAssetByIdHandler_ReturnsNullWhenAssetMissing()
    {
        var handler = new GetAssetByIdHandler(CreateUnitOfWork());
        var dto = await handler.Handle(new GetAssetByIdQuery(Guid.NewGuid()), default);
        dto.Should().BeNull();
    }

    [Fact(Skip = "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.")]
    public async Task TagExistsAsync_AfterCreateAssetHandler_FindsTheNewAsset()
    {
        Guid categoryId;
        await using (var ctx = _fixture.CreateContext())
        {
            var category = Category.Create("TagExists Cat", "for tests");
            ctx.Categories.Add(category);
            await ctx.SaveChangesAsync();
            categoryId = category.Id;
        }

        // Use the real CreateAssetHandler + EF UoW
        var uow = CreateUnitOfWork();
        var handler = new CreateAssetHandler(uow);
        var dto = new AssetFlow.Application.Dtos.CreateAssetDto(
            "AST-90003", "TagExists Laptop", categoryId, null, null, null, null, null, null);
        var command = new CreateAssetCommand(dto, "user-1");
        var newId = await handler.Handle(command, default);
        newId.Should().NotBeEmpty();

        // Verify: subsequent IAssetRepository.TagExistsAsync finds it
        var check = await uow.Assets.TagExistsAsync(AssetTag.Create("AST-90003"));
        check.Should().BeTrue();
    }

    [Fact(Skip = "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.")]
    public async Task GetDashboardSummaryHandler_AggregatesViaSql()
    {
        // Use a fresh in-memory-style isolated DB so counts are exact.
        var isolatedDbPath = Path.Combine(Path.GetTempPath(),
            $"assetflow-isolated-dash-{Guid.NewGuid():N}.db");

        try
        {
            var options = new DbContextOptionsBuilder<AssetFlowDbContext>()
                .UseSqlite($"Data Source={isolatedDbPath}")
                .Options;
            using (var ctx = new AssetFlowDbContext(options))
            {
                ctx.Database.Migrate();

                var category = Category.Create("Dashboard Cat", "for tests");
                ctx.Categories.Add(category);
                await ctx.SaveChangesAsync();

                ctx.Assets.Add(Asset.Create(AssetTag.Create("AST-80001"), "Available", null, category.Id));
                var assigned = Asset.Create(AssetTag.Create("AST-80002"), "Assigned", null, category.Id);
                assigned.AssignTo(assigned.Id);
                ctx.Assets.Add(assigned);
                await ctx.SaveChangesAsync();

                var assetForIssue = ctx.Assets.First(a => a.Tag.Value == "AST-80001");
                ctx.AssetIssues.Add(AssetIssue.Create(assetForIssue.Id, "tester", "Test issue", new AssetFlow.Tests.Fakes.FakeDateTimeProvider()));
                await ctx.SaveChangesAsync();
            }

            var uow = CreateIsolatedUnitOfWork(options);
            var handler = new GetDashboardSummaryHandler(uow);
            var summary = await handler.Handle(new GetDashboardSummaryQuery(), default);

            summary.TotalAssets.Should().Be(2);
            summary.AvailableAssets.Should().Be(1);
            summary.AssignedAssets.Should().Be(1);
            summary.OpenIssues.Should().Be(1);
            summary.ActiveAssignments.Should().Be(0);
        }
        finally
        {
            try { if (File.Exists(isolatedDbPath)) File.Delete(isolatedDbPath); } catch { }
        }
    }

    [Fact(Skip = "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.")]
    public async Task GetAssetsHandler_FiltersViaSql()
    {
        var isolatedDbPath = Path.Combine(Path.GetTempPath(),
            $"assetflow-isolated-assets-{Guid.NewGuid():N}.db");

        try
        {
            var options = new DbContextOptionsBuilder<AssetFlowDbContext>()
                .UseSqlite($"Data Source={isolatedDbPath}")
                .Options;
            using (var ctx = new AssetFlowDbContext(options))
            {
                ctx.Database.Migrate();

                var category = Category.Create("Filter Cat", "for tests");
                ctx.Categories.Add(category);
                await ctx.SaveChangesAsync();

                ctx.Assets.Add(Asset.Create(AssetTag.Create("AST-80101"), "A1", null, category.Id));
                ctx.Assets.Add(Asset.Create(AssetTag.Create("AST-80102"), "A2", null, category.Id));
                var assigned = Asset.Create(AssetTag.Create("AST-80103"), "A3", null, category.Id);
                assigned.AssignTo(assigned.Id);
                ctx.Assets.Add(assigned);
                await ctx.SaveChangesAsync();
            }

            var uow = CreateIsolatedUnitOfWork(options);
            var handler = new GetAssetsHandler(uow);
            var result = await handler.Handle(
                new GetAssetsQuery(AssetStatus.Available, null, 1, 50), default);

            result.TotalCount.Should().Be(2);
            result.Items.Should().OnlyContain(a => a.Status == AssetStatus.Available);
        }
        finally
        {
            try { if (File.Exists(isolatedDbPath)) File.Delete(isolatedDbPath); } catch { }
        }
    }

    private static AssetFlow.Infrastructure.Repositories.UnitOfWork CreateIsolatedUnitOfWork(
        DbContextOptions<AssetFlowDbContext> options)
    {
        var ctx = new AssetFlowDbContext(options);
        return new AssetFlow.Infrastructure.Repositories.UnitOfWork(ctx);
    }
}