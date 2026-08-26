using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.ValueObjects;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new asset. Rejects duplicate tags with an
/// <see cref="InvalidOperationException"/> and lets domain-level
/// validation (tag format, name) propagate.
/// </summary>
public class CreateAssetHandler : IRequestHandler<CreateAssetCommand, Guid>
{
    private readonly IUnitOfWork _uow;

    public CreateAssetHandler(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<Guid> Handle(CreateAssetCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;
        var tag = AssetTag.Create(dto.Tag); // throws ArgumentException for invalid format

        if (await _uow.Assets.TagExistsAsync(tag, cancellationToken))
            throw new InvalidOperationException(
                $"Asset tag '{dto.Tag}' is already in use.");

        var asset = Asset.Create(
            tag,
            dto.Name,
            dto.CategoryId,
            dto.VendorId,
            dto.SerialNumber,
            dto.Model,
            dto.PurchaseDate,
            dto.WarrantyExpiresAt,
            dto.Notes);

        await _uow.Assets.AddAsync(asset, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return asset.Id;
    }
}