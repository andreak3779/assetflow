using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// Smoke tests verifying the in-memory fakes behave deterministically and
/// expose state through the IUnitOfWork interface correctly. These tests
/// catch interface drift early — before any handler test depends on the fakes.
/// </summary>
public class FakeUnitOfWorkTests
{
    [Fact]
    public async Task SaveChangesAsync_ShouldIncrementCallCount()
    {
        var uow = new FakeUnitOfWork();

        var first = await uow.SaveChangesAsync();
        var second = await uow.SaveChangesAsync();

        first.Should().Be(1);
        second.Should().Be(1); // fake always returns 1, but the counter tracks calls
        uow.SaveChangesCallCount.Should().Be(2);
    }

    [Fact]
    public async Task Assets_AddThenGetById_ShouldReturnSameInstance()
    {
        var uow = new FakeUnitOfWork();
        var asset = new AssetBuilder().Build();
        await uow.Assets.AddAsync(asset);

        var fetched = await uow.Assets.GetByIdAsync(asset.Id);

        fetched.Should().BeSameAs(asset);
    }

    [Fact]
    public async Task Assets_TagExistsAsync_ShouldReturnTrueForExistingTag()
    {
        var uow = new FakeUnitOfWork();
        var asset = new AssetBuilder().WithTag("AST-00042").Build();
        await uow.Assets.AddAsync(asset);

        var exists = await uow.Assets.TagExistsAsync(AssetTag.Create("AST-00042"));

        exists.Should().BeTrue();
    }

    [Fact]
    public async Task Assets_TagExistsAsync_ShouldReturnFalseForUnknownTag()
    {
        var uow = new FakeUnitOfWork();

        var exists = await uow.Assets.TagExistsAsync(AssetTag.Create("AST-99999"));

        exists.Should().BeFalse();
    }

    [Fact]
    public async Task Assets_GetPagedAsync_ShouldRespectPageNumberAndSize()
    {
        var uow = new FakeUnitOfWork();
        for (var i = 0; i < 25; i++)
            await uow.Assets.AddAsync(new AssetBuilder().WithTag($"AST-{i:00000}").Build());

        var page1 = await uow.Assets.GetPagedAsync(1, 10);
        var page2 = await uow.Assets.GetPagedAsync(2, 10);
        var page3 = await uow.Assets.GetPagedAsync(3, 10);

        page1.Should().HaveCount(10);
        page2.Should().HaveCount(10);
        page3.Should().HaveCount(5);
    }

    [Fact]
    public async Task AssetAssignments_GetActiveByAssetIdAsync_ShouldReturnOnlyActive()
    {
        var uow = new FakeUnitOfWork();
        var assetId = Guid.NewGuid();

        var closed = new AssetAssignmentBuilder()
            .ForAsset(assetId)
            .BuildClosed();
        var active = new AssetAssignmentBuilder()
            .ForAsset(assetId)
            .Build();
        await uow.AssetAssignments.AddAsync(closed);
        await uow.AssetAssignments.AddAsync(active);

        var fetched = await uow.AssetAssignments.GetActiveByAssetIdAsync(assetId);

        fetched.Should().NotBeNull();
        fetched!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Reset_ShouldClearAllStoresAndCounter()
    {
        var uow = new FakeUnitOfWork();
        await uow.Assets.AddAsync(new AssetBuilder().Build());
        await uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().Build());
        await uow.SaveChangesAsync();

        uow.Reset();

        uow.Assets.All.Should().BeEmpty();
        uow.AssetAssignments.All.Should().BeEmpty();
        uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public void IUnitOfWork_Properties_ShouldExposeFakesAsInterfaces()
    {
        IUnitOfWork uow = new FakeUnitOfWork();

        // Assert: each property is the underlying fake, but typed as the interface.
        uow.Assets.Should().BeAssignableTo<IAssetRepository>();
        uow.AssetAssignments.Should().BeAssignableTo<IAssetAssignmentRepository>();
        uow.Employees.Should().BeAssignableTo<IEmployeeRepository>();
        uow.Vendors.Should().BeAssignableTo<IVendorRepository>();
        uow.Categories.Should().BeAssignableTo<ICategoryRepository>();
        uow.Departments.Should().BeAssignableTo<IDepartmentRepository>();
        uow.MaintenanceRecords.Should().BeAssignableTo<IMaintenanceRecordRepository>();
        uow.AssetIssues.Should().BeAssignableTo<IAssetIssueRepository>();
    }
}