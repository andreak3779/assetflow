using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to transition an <c>AssetIssue</c> to a new status.
/// Issue lifecycle: Open -> InProgress -> Resolved -> Closed.
/// </summary>
/// <param name="IssueId">The issue being updated.</param>
/// <param name="NewStatus">Target status. The handler validates the transition.</param>
/// <param name="ResolutionNotes">Required when transitioning to <c>Resolved</c>.</param>
public record UpdateIssueStatusCommand(
    Guid IssueId,
    AssetIssueStatus NewStatus,
    string? ResolutionNotes) : IRequest<Guid>;