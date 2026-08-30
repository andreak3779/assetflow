using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.ValueObjects;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new asset. Rejects duplicate tags with
/// <see cref="DuplicateAssetTagException"/> (mapped to HTTP 409 by the
/// global exception middleware) and lets domain-level validation
/// (tag format, name) propagate as <see cref="System.ArgumentException"/>
/// (mapped to HTTP 400).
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
            throw new DuplicateAssetTagException(dto.Tag);

        var asset = Asset.Create(
            tag,
            dto.Name,
            dto.CategoryId,
            dto.VendorId,
            dto.SerialNumber,
            dto.Model,
            dto.Description,
            dto.PurchaseDate,
            dto.PurchaseCost,
            dto.WarrantyExpiry,
            dto.Notes);

        await _uow.Assets.AddAsync(asset, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return asset.Id;
    }
}