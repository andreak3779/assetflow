using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// P2 close-out: tests for <see cref="UpdateMaintenanceHandler"/>.
/// Mirrors the Vendor update coverage: happy path, not-found, lifecycle
/// guard (cannot edit non-Scheduled records).
/// </summary>
public class UpdateMaintenanceHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private UpdateMaintenanceHandler CreateHandler() => new(_uow);

    private static UpdateMaintenanceCommand ValidCommand(Guid recordId) => new(
        MaintenanceRecordId: recordId,
        Title: "Battery replacement (updated)",
        Description: "Updated description with vendor notes.",
        Type: MaintenanceType.Upgrade,
        VendorId: Guid.NewGuid(),
        Cost: 250.00m,
        ScheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10),
        Notes: "Rescheduled from previous slot");

    [Fact]
    public async Task Handle_WhenRecordScheduled_ShouldUpdateAndReturnTrue()
    {
        var record = new MaintenanceRecordBuilder().WithTitle("Old title").Build();
        await _uow.MaintenanceRecords.AddAsync(record);

        var result = await CreateHandler().Handle(ValidCommand(record.Id), default);

        result.Should().BeTrue();
        var reloaded = await _uow.MaintenanceRecords.GetByIdAsync(record.Id);
        reloaded!.Title.Should().Be("Battery replacement (updated)");
        reloaded.Type.Should().Be(MaintenanceType.Upgrade);
        reloaded.VendorId.Should().NotBeNull();
        reloaded.Cost.Should().Be(250.00m);
    }

    [Fact]
    public async Task Handle_WhenRecordMissing_ShouldThrowKeyNotFoundException()
    {
        var act = async () => await CreateHandler().Handle(
            ValidCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*was not found*");
    }

    [Fact]
    public async Task Handle_WhenRecordInProgress_ShouldThrowInvalidStatusTransition()
    {
        var record = new MaintenanceRecordBuilder().BuildInProgress();
        await _uow.MaintenanceRecords.AddAsync(record);

        var act = async () => await CreateHandler().Handle(
            ValidCommand(record.Id), default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>()
            .WithMessage("*InProgress*");
    }

    [Fact]
    public async Task Handle_WhenRecordCompleted_ShouldThrowInvalidStatusTransition()
    {
        var record = new MaintenanceRecordBuilder().BuildCompleted();
        await _uow.MaintenanceRecords.AddAsync(record);

        var act = async () => await CreateHandler().Handle(
            ValidCommand(record.Id), default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>()
            .WithMessage("*Completed*");
    }

    [Fact]
    public async Task Handle_WhenRecordCancelled_ShouldThrowInvalidStatusTransition()
    {
        var record = new MaintenanceRecordBuilder().BuildCancelled();
        await _uow.MaintenanceRecords.AddAsync(record);

        var act = async () => await CreateHandler().Handle(
            ValidCommand(record.Id), default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>()
            .WithMessage("*Cancelled*");
    }
}
