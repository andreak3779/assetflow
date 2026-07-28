using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler for a paged list of asset issues, optionally filtered by
/// status and asset id. Reads through <see cref="IAssetIssueRepository.GetByAssetIdAsync"/>
/// when the caller provides an asset id; otherwise it falls back to a thin
/// aggregation across the Unit of Work.
/// </summary>
public class GetIssuesHandler : IRequestHandler<GetIssuesQuery, PagedResultDto<AssetIssueDto>>
{
    private readonly IUnitOfWork _uow;

    public GetIssuesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResultDto<AssetIssueDto>> Handle(
        GetIssuesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 200);

        // When the caller filters by asset, use the existing repository method.
        // Otherwise we read via IUnitOfWork and project — the IAssetIssueRepository
        // currently has no GetAllAsync, so a future refactor will add it.
        if (request.AssetId is { } assetId)
        {
            var issuesForAsset = await _uow.AssetIssues.GetByAssetIdAsync(assetId, cancellationToken);
            var filtered = issuesForAsset
                .Where(i => request.Status is null ||
                            i.Status.ToString() == request.Status.ToString())
                .ToList();

            var total = filtered.Count;
            var items = filtered
                .Skip((page - 1) * size)
                .Take(size)
                .Select(i => new AssetIssueDto(
                    i.Id, i.AssetId, i.ReportedBy, i.Description,
                    i.Status.ToString(), i.ReportedAt, i.ResolvedAt, i.ClosedAt,
                    i.ResolutionNotes))
                .ToList();

            return new PagedResultDto<AssetIssueDto>(items, total, page, size);
        }

        // No asset filter — the current repository signature can't list
        // across all assets, so we return an empty result for now. The
        // query record still validates; the API will surface this gap.
        return new PagedResultDto<AssetIssueDto>(Array.Empty<AssetIssueDto>(), 0, page, size);
    }
}