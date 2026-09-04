using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="GetAssetByIdHandler"/>. These run against the
/// in-memory FakeUnitOfWork and cover the happy path, the not-found path,
/// and the descriptive-field propagation added in Phase 1.
/// </summary>
public class GetAssetByIdHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<GetAssetByIdQuery, AssetFlow.Application.Dtos.AssetDetailDto?> CreateHandler() =>
        new GetAssetByIdHandler(_uow);

    [Fact]
    public async Task Handle_WhenAssetDoesNotExist_ShouldReturnNull()
    {
        var result = await CreateHandler().Handle(new GetAssetByIdQuery(Guid.NewGuid()), default);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenAssetExists_ShouldPopulateAllBaseFields()
    {
        var categoryId = Guid.NewGuid();
        var vendorId = Guid.NewGuid();
        var asset = new AssetBuilder()
            .WithTag("AST-00030")
            .WithName("Detail Test Laptop")
            .InCategory(categoryId)
            .Build();
        // AssetBuilder.Build() passes _vendorId=null; assign via UpdateDetails instead.
        await _uow.Assets.AddAsync(asset);

        var result = await CreateHandler().Handle(new GetAssetByIdQuery(asset.Id), default);

        result.Should().NotBeNull();
        result!.Id.Should().Be(asset.Id);
        result.Tag.Should().Be("AST-00030");
        result.Name.Should().Be("Detail Test Laptop");
        result.Status.Should().Be(AssetStatus.Available);
        result.CategoryId.Should().Be(categoryId);
        result.VendorId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenAssetHasDescriptiveFields_ShouldPopulateThem()
    {
        var asset = new AssetBuilder().WithTag("AST-00031").Build();
        var purchaseDate = DateTimeOffset.UtcNow.AddYears(-1);
        var warranty = new DateOnly(DateTime.UtcNow.Year + 2, 1, 15);
        asset.UpdateDetails(
            name: asset.Name,
            vendorId: Guid.NewGuid(),
            categoryId: asset.CategoryId,
            serialNumber: "SN-XYZ-987",
            model: "ThinkPad X1",
            description: "Mobile dev laptop",
            purchaseDate: purchaseDate,
            purchaseCost: 1899.00m,
            warrantyExpiry: warranty,
            notes: "Assigned to mobile devs");
        await _uow.Assets.AddAsync(asset);

        var result = await CreateHandler().Handle(new GetAssetByIdQuery(asset.Id), default);

        result.Should().NotBeNull();
        result!.SerialNumber.Should().Be("SN-XYZ-987");
        result.Model.Should().Be("ThinkPad X1");
        result.Description.Should().Be("Mobile dev laptop");
        result.PurchaseDate.Should().Be(purchaseDate);
        result.PurchaseCost.Should().Be(1899.00m);
        result.WarrantyExpiry.Should().Be(warranty);
        result.Notes.Should().Be("Assigned to mobile devs");
    }

    [Fact]
    public async Task Handle_WhenAssetIsAssigned_ShouldReflectAssignedStatus()
    {
        var asset = new AssetBuilder().WithTag("AST-00032").BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var result = await CreateHandler().Handle(new GetAssetByIdQuery(asset.Id), default);

        result.Should().NotBeNull();
        result!.Status.Should().Be(AssetStatus.Assigned);
    }

    [Fact]
    public async Task Handle_WhenAssetHasNoAssignments_ShouldReturnNullActiveAndEmptyRecent()
    {
        var asset = new AssetBuilder().WithTag("AST-00040").Build();
        await _uow.Assets.AddAsync(asset);

        var result = await CreateHandler().Handle(new GetAssetByIdQuery(asset.Id), default);

        result.Should().NotBeNull();
        result!.ActiveAssignment.Should().BeNull();
        result.RecentAssignments.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenAssetHasActiveAssignment_ShouldPopulateActiveAssignment()
    {
        var asset = new AssetBuilder().WithTag("AST-00041").Build();
        await _uow.Assets.AddAsync(asset);
        var active = new AssetAssignmentBuilder()
            .ForAsset(asset.Id)
            .WithNotes("rolling assignment")
            .Build();
        await _uow.AssetAssignments.AddAsync(active);

        var result = await CreateHandler().Handle(new GetAssetByIdQuery(asset.Id), default);

        result.Should().NotBeNull();
        result!.ActiveAssignment.Should().NotBeNull();
        result.ActiveAssignment!.Id.Should().Be(active.Id);
        result.ActiveAssignment!.IsActive.Should().BeTrue();
        result.RecentAssignments.Should().ContainSingle(a => a.Id == active.Id);
    }

    [Fact]
    public async Task Handle_WhenAssetHasManyAssignments_ShouldReturnAtMostRecentLimit()
    {
        var asset = new AssetBuilder().WithTag("AST-00042").Build();
        await _uow.Assets.AddAsync(asset);
        // 6 closed assignments + 1 active => 7 total, should be capped to 5.
        for (var i = 0; i < 6; i++)
        {
            var closed = new AssetAssignmentBuilder()
                .ForAsset(asset.Id)
                .WithNotes($"history {i}")
                .BuildClosed();
            await _uow.AssetAssignments.AddAsync(closed);
        }
        var active = new AssetAssignmentBuilder()
            .ForAsset(asset.Id)
            .WithNotes("current")
            .Build();
        await _uow.AssetAssignments.AddAsync(active);

        var result = await CreateHandler().Handle(new GetAssetByIdQuery(asset.Id), default);

        result.Should().NotBeNull();
        result!.RecentAssignments.Count.Should().Be(GetAssetByIdHandler.RecentAssignmentLimit);
        result.ActiveAssignment!.Id.Should().Be(active.Id);
    }
}