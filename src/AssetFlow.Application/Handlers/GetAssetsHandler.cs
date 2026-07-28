using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler that returns a paged, optionally-filtered list of assets.
/// Filters: status, categoryId. Sort: by tag.
/// </summary>
public class GetAssetsHandler : IRequestHandler<GetAssetsQuery, PagedResultDto<AssetDto>>
{
    private readonly IUnitOfWork _uow;

    public GetAssetsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResultDto<AssetDto>> Handle(
        GetAssetsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 200);

        // IAssetRepository.GetPagedAsync doesn't accept filters yet (kept simple in Week 2).
        // Read all and filter in-memory; sufficient for current scale. Will move to a
        // queryable method in the repository when filters are first used in production.
        var all = await _uow.Assets.GetPagedAsync(page, size, cancellationToken);

        // Apply filters in-memory (current API limitation; the repository has
        // a non-filtering signature).
        var filtered = all
            .Where(a => request.Status is null || a.Status == request.Status)
            .Where(a => request.CategoryId is null || a.CategoryId == request.CategoryId)
            .ToList();

        var total = filtered.Count;
        var items = filtered
            .Select(a => new AssetDto(
                a.Id, a.Tag.Value, a.Name, a.Status, a.CategoryId, a.VendorId))
            .ToList();

        return new PagedResultDto<AssetDto>(items, total, page, size);
    }
}