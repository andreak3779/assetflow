using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="CreateMaintenanceRecordHandler"/>.
/// Creating a maintenance record also flips the asset into
/// <c>UnderMaintenance</c> so it cannot be assigned.
/// </summary>
public class CreateMaintenanceRecordHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private IRequestHandler<CreateMaintenanceRecordCommand, Guid> CreateHandler() =>
        new CreateMaintenanceRecordHandler(_uow, _clock);

    [Fact]
    public async Task Handle_WhenAssetIsAvailable_ShouldCreateRecordAndSetAssetUnderMaintenance()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateMaintenanceRecordCommand(
            AssetId: asset.Id,
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);

        // Act
        var id = await CreateHandler().Handle(command, default);

        // Assert
        id.Should().NotBeEmpty();
        _uow.MaintenanceRecords.All.Should().HaveCount(1);
        _uow.SaveChangesCallCount.Should().Be(1);
        asset.Status.Should().Be(AssetStatus.UnderMaintenance);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new CreateMaintenanceRecordCommand(
            AssetId: Guid.NewGuid(),
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.MaintenanceRecords.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenAssetAlreadyUnderMaintenance_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateMaintenanceRecordCommand(
            AssetId: asset.Id,
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetAlreadyRetired_ShouldThrowInvalidStatusTransitionExceptionAndNotSave()
    {
        // Retired is a terminal state — you cannot send a Retired asset to maintenance.
        var asset = new AssetBuilder().BuildRetired();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateMaintenanceRecordCommand(
            AssetId: asset.Id,
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetIsAssigned_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        // Regression for bug #2: SendToMaintenance used to allow an Assigned asset
        // through, which would have left the asset UnderMaintenance while an
        // AssetAssignment row still had ReturnedAt == null. Caller must close the
        // active assignment first (via ReturnAssetHandler).
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateMaintenanceRecordCommand(
            AssetId: asset.Id,
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.MaintenanceRecords.All.Should().BeEmpty();
    }
}