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
            description: "Battery replacement",
            performedBy: "tech-1",
            dateTimeProvider: clock);

    [Fact]
    public void Create_ShouldReturnRecordWithScheduledStatusAndAssignedAtFromClock()
    {
        // Act
        var record = CreateScheduledRecord(_clock);

        // Assert
        record.Should().NotBeNull();
        record.Id.Should().NotBeEmpty();
        record.Status.Should().Be(MaintenanceStatus.Scheduled);
        record.ScheduledAt.Should().Be(_clock.UtcNow);
        record.CompletedAt.Should().BeNull();
        record.CancelledAt.Should().BeNull();
    }

    [Fact]
    public void Complete_WhenScheduled_ShouldSetStatusToCompletedWithCompletedAtFromClock()
    {
        // Arrange
        var record = CreateScheduledRecord(_clock);
        _clock.AdvanceBy(TimeSpan.FromDays(2));

        // Act
        record.Complete(_clock, resolutionNotes: "Battery swapped successfully.");

        // Assert
        record.Status.Should().Be(MaintenanceStatus.Completed);
        record.CompletedAt.Should().Be(_clock.UtcNow);
        record.CancelledAt.Should().BeNull();
        record.ResolutionNotes.Should().Be("Battery swapped successfully.");
    }

    [Fact]
    public void Cancel_WhenScheduled_ShouldSetStatusToCancelledWithCancelledAtFromClock()
    {
        // Arrange
        var record = CreateScheduledRecord(_clock);
        _clock.AdvanceBy(TimeSpan.FromHours(5));

        // Act
        record.Cancel(_clock, reason: "Duplicate work order.");

        // Assert
        record.Status.Should().Be(MaintenanceStatus.Cancelled);
        record.CancelledAt.Should().Be(_clock.UtcNow);
        record.CompletedAt.Should().BeNull();
        record.CancellationReason.Should().Be("Duplicate work order.");
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ShouldThrowInvalidStatusTransitionException()
    {
        // Arrange
        var record = CreateScheduledRecord(_clock);
        record.Complete(_clock, "Done.");

        // Act
        var act = () => record.Complete(_clock, "Trying again.");

        // Assert
        act.Should().Throw<InvalidStatusTransitionException>();
    }
}
