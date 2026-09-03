using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P3.1.a: assembles the assets-by-status report. Read-only — does not
/// touch <c>SaveChanges</c>. Authorization (Admin or Auditor) is enforced
/// at the controller, not here.
/// </summary>
public class GetAssetsByStatusReportHandler
    : IRequestHandler<GetAssetsByStatusReportQuery, AssetsByStatusReportDto>
{
    private readonly IUnitOfWork _uow;

    public GetAssetsByStatusReportHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AssetsByStatusReportDto> Handle(
        GetAssetsByStatusReportQuery request, CancellationToken cancellationToken)
    {
        var byStatus = await _uow.Assets.GetCountByStatusAsync(cancellationToken);

        // Emit one row per AssetStatus in declaration order so the chart
        // legend stays stable across renders. Every enum value appears in
        // the output (zero counts included) — the dashboard renders a
        // complete bar chart instead of missing bars on rare statuses.
        var rows = byStatus
            .OrderBy(kv => kv.Key)
            .Select(kv => new AssetsByStatusRowDto(kv.Key.ToString(), kv.Value))
            .ToList();

        return new AssetsByStatusReportDto(rows);
    }
}
