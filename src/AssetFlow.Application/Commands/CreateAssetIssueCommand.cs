using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to file a new issue against an asset (e.g. malfunction report).
/// Creates the issue in <c>Open</c> status.
///
/// P1.5: the reporting employee is no longer on the command — the
/// handler resolves it from <c>IUserContext</c> (the caller's linked
/// <c>Employee</c> row). The command is internal, not the wire
/// contract, but keeping the operator id off it matches every other
/// write command in the codebase and makes client-supplied identity
/// structurally impossible.
/// </summary>
/// <param name="AssetId">The asset the issue is filed against.</param>
/// <param name="Title">Short summary of the issue, distinct from the longer description. P2.3: required, ≤ 200 chars.</param>
/// <param name="Description">Free-form details about the issue.</param>
/// <param name="Priority">Severity at filing time. P2.3: independent of status.</param>
public record CreateAssetIssueCommand(
    Guid AssetId,
    string Title,
    string Description,
    IssuePriority Priority) : IRequest<Guid>;