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
    public string? SerialNumber { get; private set; }
    public string? Model { get; private set; }
    public DateTimeOffset? PurchaseDate { get; private set; }
    public DateTimeOffset? WarrantyExpiresAt { get; private set; }
    public string? Notes { get; private set; }

    // Parameterless ctor required by EF Core for materialization.
    // Domain code must use the static Create factory.
    private Asset()
    {
        Tag = null!;
        Name = null!;
    }

    private Asset(AssetTag tag, string name, Guid? vendorId, Guid categoryId)
    {
        Id = Guid.NewGuid();
        Tag = tag;
        Name = name;
        VendorId = vendorId;
        CategoryId = categoryId;
    }

    /// <summary>
    /// Creates a new asset. The category id is required (FK constraint);
    /// pass <see cref="Guid.Empty"/> only when the asset is intentionally
    /// uncategorised — callers should resolve a real category id first.
    /// </summary>
    public static Asset Create(AssetTag tag, string name, Guid? vendorId, Guid categoryId)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("CategoryId must be a non-empty Guid.", nameof(categoryId));

        return new Asset(tag, name, vendorId, categoryId);
    }

    /// <summary>
    /// Updates the freely-editable descriptive fields on an asset. Status
    /// transitions are intentionally excluded — those go through the
    /// state machine methods (<see cref="AssignTo"/>, <see cref="Return"/>,
    /// <see cref="SendToMaintenance"/>, <see cref="Retire"/>, <see cref="Dispose"/>).
    /// </summary>
    public void UpdateDetails(
        string name,
        Guid? vendorId,
        Guid categoryId,
        string? serialNumber,
        string? model,
        DateTimeOffset? purchaseDate,
        DateTimeOffset? warrantyExpiresAt,
        string? notes)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be null or empty.", nameof(name));
        if (categoryId == Guid.Empty)
            throw new ArgumentException("CategoryId must be a non-empty Guid.", nameof(categoryId));

        Name = name;
        VendorId = vendorId;
        CategoryId = categoryId;
        SerialNumber = serialNumber;
        Model = model;
        PurchaseDate = purchaseDate;
        WarrantyExpiresAt = warrantyExpiresAt;
        Notes = notes;
    }

    public void AssignTo(Guid employeeId)
    {
        if (Status == AssetStatus.Assigned)
            throw new AssetAlreadyAssignedException(employeeId);

        if (Status != AssetStatus.Available)
            throw new AssetNotAvailableException(employeeId);

        Status = AssetStatus.Assigned;
    }

    public void SendToMaintenance()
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