using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using Xunit;

namespace AssetFlow.Tests.Unit.Domain;

public class AssetIssueTests
{
    private readonly FakeDateTimeProvider _clock = new();

    private static AssetIssue CreateOpenIssue(IDateTimeProvider clock) =>
        AssetIssue.Create(
            assetId: Guid.NewGuid(),
            reportedBy: "user-42",
            description: "Laptop will not power on.",
            dateTimeProvider: clock);

    [Fact]
    public void Create_ShouldReturnIssueWithOpenStatusAndReportedAtFromClock()
    {
        // Act
        var issue = CreateOpenIssue(_clock);

        // Assert
        issue.Should().NotBeNull();
        issue.Id.Should().NotBeEmpty();
        issue.Status.Should().Be(AssetIssueStatus.Open);
        issue.ReportedAt.Should().Be(_clock.UtcNow);
        issue.ResolvedAt.Should().BeNull();
        issue.ClosedAt.Should().BeNull();
    }

    [Fact]
    public void StartProgress_WhenOpen_ShouldSetStatusToInProgress()
    {
        // Arrange
        var issue = CreateOpenIssue(_clock);

        // Act
        issue.StartProgress();

        // Assert
        issue.Status.Should().Be(AssetIssueStatus.InProgress);
    }

    [Fact]
    public void Resolve_WhenInProgress_ShouldSetStatusToResolvedWithResolvedAtFromClock()
    {
        // Arrange
        var issue = CreateOpenIssue(_clock);
        issue.StartProgress();
        _clock.AdvanceBy(TimeSpan.FromHours(3));

        // Act
        issue.Resolve(_clock, resolutionNotes: "Replaced power adapter.");

        // Assert
        issue.Status.Should().Be(AssetIssueStatus.Resolved);
        issue.ResolvedAt.Should().Be(_clock.UtcNow);
        issue.ClosedAt.Should().BeNull();
        issue.ResolutionNotes.Should().Be("Replaced power adapter.");
    }

    [Fact]
    public void Close_WhenResolved_ShouldSetStatusToClosedWithClosedAtFromClock()
    {
        // Arrange
        var issue = CreateOpenIssue(_clock);
        issue.StartProgress();
        issue.Resolve(_clock, "Replaced power adapter.");
        _clock.AdvanceBy(TimeSpan.FromDays(1));

        // Act
        issue.Close(_clock);

        // Assert
        issue.Status.Should().Be(AssetIssueStatus.Closed);
        issue.ClosedAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    public void StartProgress_WhenAlreadyInProgress_ShouldThrowInvalidStatusTransitionException()
    {
        // Arrange
        var issue = CreateOpenIssue(_clock);
        issue.StartProgress();

        // Act
        var act = () => issue.StartProgress();

        // Assert
        act.Should().Throw<InvalidStatusTransitionException>();
    }
}
