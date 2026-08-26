using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler for the dashboard summary. Aggregates asset counts by status
/// (via IAssetRepository.GetCountByStatusAsync), open issue count
/// (via IAssetIssueRepository.GetOpenCountAsync) and active assignment count
/// (via IAssetAssignmentRepository.GetActiveCountAsync) — all SQL-side, no
/// row materialisation.
/// </summary>
public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly IUnitOfWork _uow;

    public GetDashboardSummaryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<DashboardSummaryDto> Handle(
        GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var byStatus = await _uow.Assets.GetCountByStatusAsync(cancellationToken);
        // "Active" issues = Open OR InProgress. Resolved and Closed are excluded.
        // Renamed from GetOpenCountAsync (bug #5) to reflect the actual filter.
        var activeIssues = await _uow.AssetIssues.GetActiveCountAsync(cancellationToken);
        var activeAssignments = await _uow.AssetAssignments.GetActiveCountAsync(cancellationToken);

        return new DashboardSummaryDto(
            TotalAssets: byStatus.Values.Sum(),
            AvailableAssets: byStatus.GetValueOrDefault(Domain.Enums.AssetStatus.Available),
            AssignedAssets: byStatus.GetValueOrDefault(Domain.Enums.AssetStatus.Assigned),
            UnderMaintenanceAssets: byStatus.GetValueOrDefault(Domain.Enums.AssetStatus.UnderMaintenance),
            ActiveIssues: activeIssues,
            ActiveAssignments: activeAssignments);
    }
}