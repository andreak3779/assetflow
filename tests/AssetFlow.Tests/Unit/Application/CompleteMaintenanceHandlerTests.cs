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
/// so it can be assigned again. P2.4: optional <c>CompletedDate</c> and
/// <c>Cost</c> pass through; records in <c>InProgress</c> can also be
/// completed (Audit #4).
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
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var record = new MaintenanceRecordBuilder().ForAsset(asset.Id).Build();
        await _uow.MaintenanceRecords.AddAsync(record);

        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: record.Id,
            ResolutionNotes: "Battery replaced successfully.");

        await CreateHandler().Handle(command, default);

        record.Status.Should().Be(MaintenanceStatus.Completed);
        record.CompletedDate.Should().NotBeNull();
        record.ResolutionNotes.Should().Be("Battery replaced successfully.");
        asset.Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenRecordIsInProgress_ShouldCompleteAndSetAssetAvailable()
    {
        // P2.4 / Audit #4: long-running repairs that started early
        // (InProgress) can be completed directly.
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var record = new MaintenanceRecordBuilder().ForAsset(asset.Id).BuildInProgress();
        await _uow.MaintenanceRecords.AddAsync(record);

        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: record.Id,
            ResolutionNotes: "Finished work.");

        await CreateHandler().Handle(command, default);

        record.Status.Should().Be(MaintenanceStatus.Completed);
        asset.Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithExplicitCompletedDate_ShouldPersistIt()
    {
        // P2.4: CompletedDate pass-through. Useful when the work was
        // actually finished a day or two before the admin got around to
        // booking the record.
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var record = new MaintenanceRecordBuilder().ForAsset(asset.Id).Build();
        await _uow.MaintenanceRecords.AddAsync(record);

        var explicitDate = new DateOnly(2026, 12, 25);
        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: record.Id,
            ResolutionNotes: "Done",
            CompletedDate: explicitDate);

        await CreateHandler().Handle(command, default);

        record.CompletedDate.Should().Be(explicitDate);
    }

    [Fact]
    public async Task Handle_WithCost_ShouldPersistCostOnTheRecord()
    {
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var record = new MaintenanceRecordBuilder().ForAsset(asset.Id).Build();
        await _uow.MaintenanceRecords.AddAsync(record);

        var command = new CompleteMaintenanceCommand(
            MaintenanceRecordId: record.Id,
            ResolutionNotes: "Done",
            Cost: 199.99m);

        await CreateHandler().Handle(command, default);

        record.Cost.Should().Be(199.99m);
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
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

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