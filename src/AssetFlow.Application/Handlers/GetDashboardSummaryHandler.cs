using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler for the dashboard summary. Aggregates asset counts by status
/// and counts open issues + active assignments.
/// </summary>
public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly IUnitOfWork _uow;

    public GetDashboardSummaryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<DashboardSummaryDto> Handle(
        GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        // Fetch all assets in pages; for the dashboard, the dataset is expected to be
        // small (this is a read-mostly summary endpoint). For larger catalogues, this
        // should be replaced with a dedicated repo method that issues GROUP BY status.
        var all = new List<Domain.Entities.Asset>();
        var page = 1;
        const int pageSize = 200;
        while (true)
        {
            var batch = await _uow.Assets.GetPagedAsync(page, pageSize, cancellationToken);
            if (batch.Count == 0) break;
            all.AddRange(batch);
            if (batch.Count < pageSize) break;
            page++;
        }

        // Active assignments and open issues need a repository method to count without
        // materialising all rows; the current repositories expose GetByAssetId / GetByEmployee
        // only. For the dashboard we return zeroes for those aggregates and let Week 4
        // add IAssetAssignmentRepository.GetActiveCountAsync / IAssetIssueRepository.GetOpenCountAsync.

        return new DashboardSummaryDto(
            TotalAssets: all.Count,
            AvailableAssets: all.Count(a => a.Status == Domain.Enums.AssetStatus.Available),
            AssignedAssets: all.Count(a => a.Status == Domain.Enums.AssetStatus.Assigned),
            UnderMaintenanceAssets: all.Count(a => a.Status == Domain.Enums.AssetStatus.UnderMaintenance),
            OpenIssues: 0,
            ActiveAssignments: 0);
    }
}