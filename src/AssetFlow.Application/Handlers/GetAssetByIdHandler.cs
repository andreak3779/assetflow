using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler that returns a single asset's full detail by id.
/// Returns <c>null</c> when the asset does not exist.
/// </summary>
public class GetAssetByIdHandler : IRequestHandler<GetAssetByIdQuery, AssetDetailDto?>
{
    private readonly IUnitOfWork _uow;

    public GetAssetByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AssetDetailDto?> Handle(
        GetAssetByIdQuery request, CancellationToken cancellationToken)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken);
        if (asset is null) return null;

        return new AssetDetailDto(
            Id: asset.Id,
            Tag: asset.Tag.Value,
            Name: asset.Name,
            Status: asset.Status,
            CategoryId: asset.CategoryId,
            VendorId: asset.VendorId,
            SerialNumber: asset.SerialNumber,
            Model: asset.Model,
            Description: asset.Description,
            PurchaseDate: asset.PurchaseDate,
            PurchaseCost: asset.PurchaseCost,
            WarrantyExpiry: asset.WarrantyExpiry,
            Notes: asset.Notes);
    }
}