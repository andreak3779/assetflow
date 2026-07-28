using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to file a new issue against an asset (e.g. malfunction report).
/// Creates the issue in <c>Open</c> status.
/// </summary>
public record CreateAssetIssueCommand(
    Guid AssetId,
    string ReportedBy,
    string Description) : IRequest<Guid>;