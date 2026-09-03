using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using Xunit;

namespace AssetFlow.Tests.Unit.Domain;

public class MaintenanceRecordTests
{
    private readonly FakeDateTimeProvider _clock = new();

    private static MaintenanceRecord CreateScheduledRecord(IDateTimeProvider clock) =>
        MaintenanceRecord.Create(
            assetId: Guid.NewGuid(),
            title: "Battery replacement",
            description: "Battery no longer holds a charge.",
            type: MaintenanceType.Repair,
            loggedByUserId: FakeUserContext.DefaultUserId,
            vendorId: null,
            cost: null,
            scheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7));

    [Fact]
    public void Create_ShouldReturnRecordWithScheduledStatusAndPersistedFields()
    {
        // P2.4: Title, Type, LoggedByUserId, ScheduledDate all round-trip
        // on Create; Status defaults to Scheduled; CompletedDate is null.
        var scheduled = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(14);

        var record = MaintenanceRecord.Create(
            assetId: Guid.NewGuid(),
            title: "Battery replacement",
            description: "Battery no longer holds a charge.",
            type: MaintenanceType.Repair,
            loggedByUserId: "tech-1",
            vendorId: null,
            cost: 250.00m,
            scheduledDate: scheduled);

        record.Id.Should().NotBeEmpty();
        record.Status.Should().Be(MaintenanceStatus.Scheduled);
        record.Title.Should().Be("Battery replacement");
        record.Type.Should().Be(MaintenanceType.Repair);
        record.LoggedByUserId.Should().Be("tech-1");
        record.ScheduledDate.Should().Be(scheduled);
        record.CompletedDate.Should().BeNull();
    }

    [Fact]
    public void Create_WithNullTitle_ShouldThrowArgumentException()
    {
        // P2.4: Title is required — null is rejected by the entity itself.
        var act = () => MaintenanceRecord.Create(
            assetId: Guid.NewGuid(),
            title: null!,
            description: "Desc.",
            type: MaintenanceType.Repair,
            loggedByUserId: "tech-1",
            vendorId: null,
            cost: null,
            scheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        act.Should().Throw<ArgumentException>()
            .WithMessage("*itle*");
    }

    [Fact]
    public void Create_WithWhitespaceTitle_ShouldThrowArgumentException()
    {
        var act = () => MaintenanceRecord.Create(
            assetId: Guid.NewGuid(),
            title: "   ",
            description: "Desc.",
            type: MaintenanceType.Repair,
            loggedByUserId: "tech-1",
            vendorId: null,
            cost: null,
            scheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        act.Should().Throw<ArgumentException>()
            .WithMessage("*itle*");
    }

    [Fact]
    public void Create_WithEmptyLoggedByUserId_ShouldThrowArgumentException()
    {
        // P2.4: LoggedByUserId is the audit-trail FK to ApplicationUser.
        // Empty values are meaningless and almost certainly a wiring bug.
        var act = () => MaintenanceRecord.Create(
            assetId: Guid.NewGuid(),
            title: "Battery replacement",
            description: "Desc.",
            type: MaintenanceType.Repair,
            loggedByUserId: string.Empty,
            vendorId: null,
            cost: null,
            scheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        act.Should().Throw<ArgumentException>()
            .WithMessage("*ogged*");
    }

    [Fact]
    public void StartProgress_WhenScheduled_ShouldSetStatusToInProgress()
    {
        // P2.4 / Audit #4: InProgress is a new lifecycle state for records
        // where work has begun but not yet completed (long-running repairs).
        var record = CreateScheduledRecord(_clock);

        record.StartProgress();

        record.Status.Should().Be(MaintenanceStatus.InProgress);
    }

    [Fact]
    public void StartProgress_WhenAlreadyInProgress_ShouldThrowInvalidStatusTransitionException()
    {
        var record = CreateScheduledRecord(_clock);
        record.StartProgress();

        var act = () => record.StartProgress();

        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void StartProgress_WhenCompleted_ShouldThrowInvalidStatusTransitionException()
    {
        var record = CreateScheduledRecord(_clock);
        record.Complete(_clock, "Done");

        var act = () => record.StartProgress();

        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void Complete_WhenScheduled_ShouldSetStatusToCompletedWithCompletedDateDefaultingToToday()
    {
        var record = CreateScheduledRecord(_clock);
        _clock.AdvanceBy(TimeSpan.FromDays(2));

        var beforeComplete = _clock.UtcNow;
        record.Complete(_clock, resolutionNotes: "Battery swapped successfully.");

        record.Status.Should().Be(MaintenanceStatus.Completed);
        record.CompletedDate.Should().Be(DateOnly.FromDateTime(beforeComplete.UtcDateTime));
        record.ResolutionNotes.Should().Be("Battery swapped successfully.");
    }

    [Fact]
    public void Complete_WhenInProgress_ShouldSetStatusToCompleted()
    {
        // P2.4 / Audit #4: Complete must accept InProgress as a valid
        // pre-condition (work that started before the scheduled date
        // but finished today).
        var record = CreateScheduledRecord(_clock);
        record.StartProgress();

        record.Complete(_clock, "Finished early.");

        record.Status.Should().Be(MaintenanceStatus.Completed);
        record.ResolutionNotes.Should().Be("Finished early.");
    }

    [Fact]
    public void Complete_WithExplicitCompletedDate_ShouldUseProvidedDate()
    {
        var record = CreateScheduledRecord(_clock);
        var explicitDate = new DateOnly(2026, 12, 25);

        record.Complete(_clock, "Done", completedDate: explicitDate);

        record.CompletedDate.Should().Be(explicitDate);
    }

    [Fact]
    public void Complete_WithOptionalCost_ShouldOverwriteCost()
    {
        var record = CreateScheduledRecord(_clock);

        record.Complete(_clock, "Done", cost: 199.99m);

        record.Cost.Should().Be(199.99m);
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ShouldThrowInvalidStatusTransitionException()
    {
        var record = CreateScheduledRecord(_clock);
        record.Complete(_clock, "Done");

        var act = () => record.Complete(_clock, "Trying again.");

        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void Cancel_WhenScheduled_ShouldSetStatusToCancelled()
    {
        var record = CreateScheduledRecord(_clock);

        record.Cancel(reason: "Duplicate work order.");

        record.Status.Should().Be(MaintenanceStatus.Cancelled);
        record.CancellationReason.Should().Be("Duplicate work order.");
    }

    [Fact]
    public void Cancel_WhenInProgress_ShouldThrowInvalidStatusTransitionException()
    {
        // Audit #4: ghost cancellation is forbidden. Once work has
        // begun (InProgress) the record must be completed instead.
        var record = CreateScheduledRecord(_clock);
        record.StartProgress();

        var act = () => record.Cancel("Trying to ghost-cancel.");

        act.Should().Throw<InvalidStatusTransitionException>();
        record.Status.Should().Be(MaintenanceStatus.InProgress);
    }
}
