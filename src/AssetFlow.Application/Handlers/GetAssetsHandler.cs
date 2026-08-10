using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler that returns a paged, optionally-filtered list of assets.
/// Filters: status, categoryId. Sort: by tag.
/// Uses IAssetRepository.GetFilteredPagedAsync + GetFilteredCountAsync
/// so the filtering happens in SQL (not in-memory).
/// </summary>
public class GetAssetsHandler : IRequestHandler<GetAssetsQuery, PagedResultDto<AssetDto>>
{
    private readonly IUnitOfWork _uow;

    public GetAssetsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResultDto<AssetDto>> Handle(
        GetAssetsQuery request, CancellationToken cancellationToken)
    {
        // Validation lives in GetAssetsQueryValidator (see Application/Validators).
        // Pipeline behaviour runs validators before the handler — invalid input
        // throws FluentValidation.ValidationException and never reaches us.
        var page = request.PageNumber;
        var size = request.PageSize;

        var assets = await _uow.Assets.GetFilteredPagedAsync(
            request.Status, request.CategoryId, page, size, cancellationToken);
        var total = await _uow.Assets.GetFilteredCountAsync(
            request.Status, request.CategoryId, cancellationToken);

        var items = assets
            .Select(a => new AssetDto(
                a.Id, a.Tag.Value, a.Name, a.Status, a.CategoryId, a.VendorId))
            .ToList();

        return new PagedResultDto<AssetDto>(items, total, page, size);
    }
}