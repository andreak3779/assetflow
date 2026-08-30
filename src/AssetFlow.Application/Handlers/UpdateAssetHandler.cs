using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Updates the descriptive fields on an existing asset. Validates that the
/// asset exists; rejects with <see cref="KeyNotFoundException"/> if not.
/// Domain-level validation (Name, CategoryId) is enforced by
/// <see cref="Domain.Entities.Asset.UpdateDetails"/>.
/// </summary>
public class UpdateAssetHandler : IRequestHandler<UpdateAssetCommand, Guid>
{
    private readonly IUnitOfWork _uow;

    public UpdateAssetHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Guid> Handle(UpdateAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        asset.UpdateDetails(
            name: request.Name,
            vendorId: request.VendorId,
            categoryId: request.CategoryId,
            serialNumber: request.SerialNumber,
            model: request.Model,
            description: request.Description,
            purchaseDate: request.PurchaseDate,
            purchaseCost: request.PurchaseCost,
            warrantyExpiry: request.WarrantyExpiry,
            notes: request.Notes);

        _uow.Assets.Update(asset);
        await _uow.SaveChangesAsync(cancellationToken);

        return asset.Id;
    }
}