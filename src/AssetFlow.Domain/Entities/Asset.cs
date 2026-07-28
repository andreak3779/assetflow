using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;

namespace AssetFlow.Domain.Entities;

public class Asset
{
    public Guid Id { get; private set; }
    public AssetTag Tag { get; private set; }
    public string Name { get; private set; }
    public Guid CategoryId { get; private set; } = Guid.NewGuid();
    public AssetStatus Status { get; private set; } = AssetStatus.Available;
    public Guid? VendorId { get; private set; }

    // Parameterless ctor required by EF Core for materialization.
    // Domain code must use the static Create factory.
    private Asset()
    {
        Tag = null!;
        Name = null!;
    }

    private Asset(AssetTag tag, string name, Guid? vendorId)
    {
        Id = Guid.NewGuid();
        Tag = tag;
        Name = name;
        VendorId = vendorId;
    }
    public static Asset Create(AssetTag tag, string name, Guid? vendorId)
    {
        return new Asset(tag, name, vendorId);
    }
    public static Asset Create(AssetTag tag, string name, Guid? vendorId, Guid? categoryId)
    {
        Asset asset = Create(tag, name, vendorId);
        asset.CategoryId = categoryId ?? Guid.NewGuid();
        // Validation logic can be added here if needed
        return asset;
    }

    public void AssignTo(Guid Id)
    {
        if (Status == AssetStatus.Assigned)
            throw new AssetAlreadyAssignedException(Id);

        if (Status != AssetStatus.Available)
            throw new AssetNotAvailableException(Id);

        Status = AssetStatus.Assigned;
    }

    public void SendToMaintenance(Guid Id)
    {
        if (Status == AssetStatus.UnderMaintenance)
            throw new AssetNotAvailableException();

        if (Status == AssetStatus.Return || Status == AssetStatus.Retired || Status == AssetStatus.Disposed)
            throw new InvalidStatusTransitionException();

        Status = AssetStatus.UnderMaintenance;
    }


    public void Dispose()
    {

        if (Status == AssetStatus.Disposed || Status == AssetStatus.Available || Status == AssetStatus.Return)
            throw new InvalidStatusTransitionException();

        if (Status == AssetStatus.Assigned)
            throw new AssetCurrentlyAssignedException();

        Status = AssetStatus.Disposed;
    }
    public void Return()
    {
        // Asset can return to inventory from either Assigned (end of assignment)
        // or UnderMaintenance (end of maintenance).
        if (Status != AssetStatus.Assigned && Status != AssetStatus.UnderMaintenance)
            throw new InvalidStatusTransitionException(
                $"Cannot return an asset in status '{Status}' to inventory.");

        Status = AssetStatus.Available;
    }
    public void Retire()
    {
        if (Status == AssetStatus.Retired || Status == AssetStatus.UnderMaintenance || Status == AssetStatus.Disposed)
            throw new InvalidStatusTransitionException();

        if (Status == AssetStatus.Assigned)
            throw new AssetCurrentlyAssignedException();

        Status = AssetStatus.Retired;
    }
}