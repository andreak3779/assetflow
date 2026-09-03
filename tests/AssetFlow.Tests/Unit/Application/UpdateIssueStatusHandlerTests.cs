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
/// TDD specs for <see cref="UpdateIssueStatusHandler"/>.
/// Issue lifecycle: Open -> InProgress -> Resolved -> Closed.
/// P2.3: Resolve also stamps <c>ResolvedByUserId</c> from
/// <see cref="AssetFlow.Application.Abstractions.IUserContext"/>.
/// </summary>
public class UpdateIssueStatusHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();
    private readonly FakeUserContext _userContext = new();

    private IRequestHandler<UpdateIssueStatusCommand, Guid> CreateHandler() =>
        new UpdateIssueStatusHandler(_uow, _clock, _userContext);

    [Fact]
    public async Task Handle_StartProgress_WhenOpen_ShouldUpdateStatusToInProgress()
    {
        var issue = new AssetIssueBuilder().Build();
        await _uow.AssetIssues.AddAsync(issue);

        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.InProgress,
            ResolutionNotes: null);

        await CreateHandler().Handle(command, default);

        issue.Status.Should().Be(AssetIssueStatus.InProgress);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_Resolve_WhenInProgress_ShouldRequireResolutionNotes()
    {
        var issue = new AssetIssueBuilder().BuildInProgress();
        await _uow.AssetIssues.AddAsync(issue);

        // No resolution notes provided
        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.Resolved,
            ResolutionNotes: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*resolution*");
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Resolve_WhenInProgressWithNotes_ShouldSetStatusAndResolutionNotes()
    {
        var issue = new AssetIssueBuilder().BuildInProgress();
        await _uow.AssetIssues.AddAsync(issue);

        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.Resolved,
            ResolutionNotes: "Replaced display cable.");

        await CreateHandler().Handle(command, default);

        issue.Status.Should().Be(AssetIssueStatus.Resolved);
        issue.ResolutionNotes.Should().Be("Replaced display cable.");
        issue.ResolvedAt.Should().NotBeNull();
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_Resolve_ShouldStampResolvedByUserIdFromUserContext()
    {
        // P2.3 audit trail: Resolve records who resolved the issue.
        // The default FakeUserContext UserId is "user-1" — we assert
        // here that the handler wires it through to the entity.
        _userContext.UserId = "manager-99";

        var issue = new AssetIssueBuilder().BuildInProgress();
        await _uow.AssetIssues.AddAsync(issue);

        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.Resolved,
            ResolutionNotes: "Replaced cable.");

        await CreateHandler().Handle(command, default);

        issue.ResolvedByUserId.Should().Be("manager-99");
    }

    [Fact]
    public async Task Handle_Resolve_WhenAnonymous_ShouldThrowUnauthorizedAccessExceptionAndNotSave()
    {
        // P1.5 hard requirement: no anonymous resolution. The
        // controller's [Authorize] attribute normally enforces this,
        // but the handler re-checks defensively in case the attribute
        // is ever forgotten.
        _userContext.UserId = null;

        var issue = new AssetIssueBuilder().BuildInProgress();
        await _uow.AssetIssues.AddAsync(issue);

        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.Resolved,
            ResolutionNotes: "Replaced cable.");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        issue.Status.Should().Be(AssetIssueStatus.InProgress);
        issue.ResolvedByUserId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Close_WhenResolved_ShouldSetStatusToClosed()
    {
        var issue = new AssetIssueBuilder().BuildResolved("Replaced display cable");
        await _uow.AssetIssues.AddAsync(issue);

        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.Closed,
            ResolutionNotes: null);

        await CreateHandler().Handle(command, default);

        issue.Status.Should().Be(AssetIssueStatus.Closed);
        issue.ClosedAt.Should().NotBeNull();
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenIssueNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new UpdateIssueStatusCommand(
            IssueId: Guid.NewGuid(),
            NewStatus: AssetIssueStatus.InProgress,
            ResolutionNotes: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_StartProgress_WhenAlreadyInProgress_ShouldThrowInvalidStatusTransitionExceptionAndNotSave()
    {
        var issue = new AssetIssueBuilder().BuildInProgress();
        await _uow.AssetIssues.AddAsync(issue);

        // Trying to start progress on an issue that is already in progress is invalid.
        var command = new UpdateIssueStatusCommand(
            IssueId: issue.Id,
            NewStatus: AssetIssueStatus.InProgress,
            ResolutionNotes: null);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}