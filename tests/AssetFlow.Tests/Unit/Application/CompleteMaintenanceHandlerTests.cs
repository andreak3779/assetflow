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
/// TDD specs for <see cref="CompleteMaintenanceHandler"/>.
/// Completing a maintenance record sets the asset back to <c>Available</c>
/// so it can be assigned again.
/// </summary>
public class CompleteMaintenanceHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private IRequestHandler<CompleteMaintenanceCommand, Guid> CreateHandler() =>
        new CompleteMaintenanceHandler(_uow, _clock);

    [Fact]
    public async Task Handle_WhenRecordIsScheduled_ShouldCompleteAndSetAssetAvailable()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance(asset.Id);
        await _uow.Assets.AddAsync(asset);

        var record = new MaintenanceRecordBuilder().ForAsset(asset.Id).Build();
        await _uow.MaintenanceRecords.AddAsync(record);

        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: record.Id,
            ResolutionNotes: "Battery replaced successfully.");

        // Act
        await CreateHandler().Handle(command, default);

        // Assert
        record.Status.Should().Be(MaintenanceStatus.Completed);
        record.CompletedAt.Should().NotBeNull();
        record.ResolutionNotes.Should().Be("Battery replaced successfully.");
        asset.Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenRecordNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: Guid.NewGuid(),
            ResolutionNotes: "Done");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenRecordAlreadyCompleted_ShouldThrowInvalidStatusTransitionExceptionAndNotSave()
    {
        // Asset is UnderMaintenance (record exists)
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance(asset.Id);
        await _uow.Assets.AddAsync(asset);

        // Record already completed
        var record = new MaintenanceRecordBuilder()
            .ForAsset(asset.Id)
            .BuildCompleted("First completion notes");
        await _uow.MaintenanceRecords.AddAsync(record);

        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: record.Id,
            ResolutionNotes: "Second completion attempt");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}