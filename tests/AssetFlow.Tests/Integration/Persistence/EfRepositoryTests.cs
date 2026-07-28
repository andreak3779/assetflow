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

    [Fact]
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

            var employee = Employee.Create("Jane", "Doe", "jane@example.com");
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

    [Fact]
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
}