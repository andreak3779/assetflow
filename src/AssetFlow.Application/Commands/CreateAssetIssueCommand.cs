using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to file a new issue against an asset (e.g. malfunction report).
/// Creates the issue in <c>Open</c> status.
/// </summary>
/// <param name="AssetId">The asset the issue is filed against.</param>
/// <param name="ReportedByEmployeeId">FK to the employee filing the issue. P2.3: replaces the old string <c>ReportedBy</c>.</param>
/// <param name="Title">Short summary of the issue, distinct from the longer description. P2.3: required, ≤ 200 chars.</param>
/// <param name="Description">Free-form details about the issue.</param>
/// <param name="Priority">Severity at filing time. P2.3: independent of status.</param>
public record CreateAssetIssueCommand(
    Guid AssetId,
    Guid ReportedByEmployeeId,
    string Title,
    string Description,
    IssuePriority Priority) : IRequest<Guid>;