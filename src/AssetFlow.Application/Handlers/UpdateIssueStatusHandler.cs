using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Transitions an <c>AssetIssue</c> through its lifecycle:
/// <c>Open</c> -> <c>InProgress</c> -> <c>Resolved</c> -> <c>Closed</c>.
/// Resolving requires non-empty resolution notes and stamps the current
/// user as <c>ResolvedByUserId</c> (P2.3 audit trail). Domain entities
/// enforce the state-transition rules themselves.
/// </summary>
public class UpdateIssueStatusHandler : IRequestHandler<UpdateIssueStatusCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;
    private readonly IUserContext _userContext;

    public UpdateIssueStatusHandler(
        IUnitOfWork uow,
        IDateTimeProvider clock,
        IUserContext userContext)
    {
        _uow = uow;
        _clock = clock;
        _userContext = userContext;
    }

    public async Task<Guid> Handle(UpdateIssueStatusCommand request, CancellationToken cancellationToken)
    {
        var issue = await _uow.AssetIssues
            .GetByIdAsync(request.IssueId, cancellationToken)
            ?? throw new KeyNotFoundException($"Issue {request.IssueId} not found.");

        switch (request.NewStatus)
        {
            case AssetIssueStatus.InProgress:
                issue.StartProgress();
                break;

            case AssetIssueStatus.Resolved:
                if (string.IsNullOrWhiteSpace(request.ResolutionNotes))
                    throw new ArgumentException(
                        "Resolution notes are required when resolving an issue.",
                        nameof(request.ResolutionNotes));
                // P2.3: Resolve records who resolved the issue. The
                // IUserContext.RequireUserId() call is the P1.5 hard
                // requirement — the controller's [Authorize] attribute
                // guarantees an authenticated principal, but the handler
                // re-checks defensively in case the attribute is ever
                // forgotten.
                issue.Resolve(
                    _clock,
                    request.ResolutionNotes,
                    _userContext.RequireUserId());
                break;

            case AssetIssueStatus.Closed:
                issue.Close(_clock);
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(request.NewStatus),
                    $"Unsupported target status: {request.NewStatus}");
        }

        _uow.AssetIssues.Update(issue);
        await _uow.SaveChangesAsync(cancellationToken);

        return issue.Id;
    }
}