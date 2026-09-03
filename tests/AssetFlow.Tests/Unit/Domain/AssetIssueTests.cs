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
            reportedByEmployeeId: Guid.NewGuid(),
            title: "Laptop will not power on",
            description: "Laptop will not power on.",
            priority: IssuePriority.Medium,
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
    public void Create_ShouldPersistTitlePriorityAndReporterEmployeeId()
    {
        // P2.3: Title, Priority, ReportedByEmployeeId all round-trip on Create.
        var reporterId = Guid.NewGuid();

        var issue = AssetIssue.Create(
            assetId: Guid.NewGuid(),
            reportedByEmployeeId: reporterId,
            title: "Laptop will not power on",
            description: "Pressing the power button does nothing.",
            priority: IssuePriority.High,
            dateTimeProvider: _clock);

        issue.Title.Should().Be("Laptop will not power on");
        issue.Priority.Should().Be(IssuePriority.High);
        issue.ReportedByEmployeeId.Should().Be(reporterId);
    }

    [Fact]
    public void Create_WithNullTitle_ShouldThrowArgumentException()
    {
        // P2.3: Title is required — null is rejected by the entity itself.
        // (The validator enforces the same rule on the wire boundary.)
        var act = () => AssetIssue.Create(
            assetId: Guid.NewGuid(),
            reportedByEmployeeId: Guid.NewGuid(),
            title: null!,
            description: "Description.",
            priority: IssuePriority.Low,
            dateTimeProvider: _clock);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*itle*");
    }

    [Fact]
    public void Create_WithWhitespaceTitle_ShouldThrowArgumentException()
    {
        var act = () => AssetIssue.Create(
            assetId: Guid.NewGuid(),
            reportedByEmployeeId: Guid.NewGuid(),
            title: "   ",
            description: "Description.",
            priority: IssuePriority.Low,
            dateTimeProvider: _clock);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*itle*");
    }

    [Fact]
    public void Create_WithEmptyReporterId_ShouldThrowArgumentException()
    {
        // P2.3: ReportedByEmployeeId must be a real Guid — Guid.Empty is
        // meaningless and almost certainly a programming error.
        var act = () => AssetIssue.Create(
            assetId: Guid.NewGuid(),
            reportedByEmployeeId: Guid.Empty,
            title: "Some title",
            description: "Description.",
            priority: IssuePriority.Medium,
            dateTimeProvider: _clock);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*eported*");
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
        issue.Resolve(
            dateTimeProvider: _clock,
            resolutionNotes: "Replaced power adapter.",
            resolvedByUserId: "admin-user-1");

        // Assert
        issue.Status.Should().Be(AssetIssueStatus.Resolved);
        issue.ResolvedAt.Should().Be(_clock.UtcNow);
        issue.ClosedAt.Should().BeNull();
        issue.ResolutionNotes.Should().Be("Replaced power adapter.");
        issue.ResolvedByUserId.Should().Be("admin-user-1");
    }

    [Fact]
    public void Resolve_ShouldPersistResolvedByUserIdForAuditTrail()
    {
        // P2.3 audit item: ResolvedByUserId records who closed the issue.
        // The handler resolves the id from IUserContext.RequireUserId();
        // the entity just stores it.
        var issue = CreateOpenIssue(_clock);
        issue.StartProgress();

        issue.Resolve(_clock, "Replaced cable.", "manager-42");

        issue.ResolvedByUserId.Should().Be("manager-42");
    }

    [Fact]
    public void Close_WhenResolved_ShouldSetStatusToClosedWithClosedAtFromClock()
    {
        // Arrange
        var issue = CreateOpenIssue(_clock);
        issue.StartProgress();
        issue.Resolve(_clock, "Replaced power adapter.", "admin-user-1");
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
