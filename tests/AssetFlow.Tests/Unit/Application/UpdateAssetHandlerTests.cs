using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="UpdateAssetHandler"/>.
/// </summary>
public class UpdateAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<UpdateAssetCommand, Guid> CreateHandler() =>
        new UpdateAssetHandler(_uow);

    private static UpdateAssetCommand ValidCommand(Guid assetId) => new(
        AssetId: assetId,
        Name: "Renamed Laptop",
        VendorId: Guid.NewGuid(),
        CategoryId: Guid.NewGuid(),
        SerialNumber: "SN-XYZ-001",
        Model: "Latitude 5540",
        Description: "Engineering laptop",
        PurchaseDate: DateTimeOffset.UtcNow.AddYears(-1),
        PurchaseCost: 1450.00m,
        WarrantyExpiry: new DateOnly(DateTime.UtcNow.Year + 2, 1, 15),
        Notes: "Updated notes");

    [Fact]
    public async Task Handle_WhenAssetExists_ShouldUpdateAndPersist()
    {
        var asset = new AssetBuilder().WithTag("AST-00050").Build();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);
        var id = await CreateHandler().Handle(command, default);

        id.Should().Be(asset.Id);
        _uow.SaveChangesCallCount.Should().Be(1);

        var saved = _uow.Assets.All.Single();
        saved.Name.Should().Be("Renamed Laptop");
        saved.SerialNumber.Should().Be("SN-XYZ-001");
        saved.Model.Should().Be("Latitude 5540");
        saved.Notes.Should().Be("Updated notes");
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundException()
    {
        var command = ValidCommand(Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WithEmptyCategoryId_ShouldThrowArgumentExceptionAndNotSave()
    {
        var asset = new AssetBuilder().WithTag("AST-00051").Build();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id) with { CategoryId = Guid.Empty };

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WithBlankName_ShouldThrowArgumentExceptionAndNotSave()
    {
        var asset = new AssetBuilder().WithTag("AST-00052").Build();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id) with { Name = "  " };

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldNotChangeStatus()
    {
        // Asset starts Assigned; UpdateDetails should not flip the status.
        var asset = new AssetBuilder().WithTag("AST-00053").BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);
        await CreateHandler().Handle(command, default);

        _uow.Assets.All.Single().Status.Should().Be(AssetStatus.Assigned);
    }
}