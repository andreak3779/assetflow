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
    /// <summary>
    /// The employee currently holding the asset, or <c>null</c> if the asset
    /// is not assigned. Updated atomically by <see cref="AssignTo"/> and
    /// <see cref="Return"/>. Acts as a secondary guard against the
    /// "one active assignment" rule — a handler can read this without
    /// hitting the assignment repository.
    /// </summary>
    public Guid? AssignedToEmployeeId { get; private set; }
    public Guid? VendorId { get; private set; }
    public string? SerialNumber { get; private set; }
    public string? Model { get; private set; }
    public string? Description { get; private set; }
    public DateTimeOffset? PurchaseDate { get; private set; }
    public decimal? PurchaseCost { get; private set; }
    /// <summary>
    /// Date (no time component) on which the manufacturer's warranty expires.
    /// Renamed from <c>WarrantyExpiresAt</c> in P2.2 to match the plan's
    /// "Domain Model" table and to use <see cref="DateOnly"/> instead of
    /// <see cref="DateTimeOffset"/> — a warranty is a calendar fact, not an
    /// instant in time.
    /// </summary>
    public DateOnly? WarrantyExpiry { get; private set; }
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
    /// Optional descriptive fields (vendor, serial, model, dates, notes)
    /// default to null; pass them to <see cref="UpdateDetails"/> later
    /// if you want to populate them at creation time.
    /// </summary>
    public static Asset Create(AssetTag tag, string name, Guid? vendorId, Guid categoryId)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("CategoryId must be a non-empty Guid.", nameof(categoryId));

        return new Asset(tag, name, vendorId, categoryId);
    }

    /// <summary>
    /// Creates a new asset with all descriptive fields populated in one
    /// factory call. Prefer this overload in <c>CreateAssetHandler</c> so
    /// the create and update code paths don't double-write the same
    /// properties (see status doc bug #4).
    /// </summary>
    public static Asset Create(
        AssetTag tag,
        string name,
        Guid categoryId,
        Guid? vendorId,
        string? serialNumber,
        string? model,
        string? description,
        DateTimeOffset? purchaseDate,
        decimal? purchaseCost,
        DateOnly? warrantyExpiry,
        string? notes)
    {
        var asset = Create(tag, name, vendorId, categoryId);
        asset.UpdateDetails(
            name: name,
            vendorId: vendorId,
            categoryId: categoryId,
            serialNumber: serialNumber,
            model: model,
            description: description,
            purchaseDate: purchaseDate,
            purchaseCost: purchaseCost,
            warrantyExpiry: warrantyExpiry,
            notes: notes);
        return asset;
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
        string? description,
        DateTimeOffset? purchaseDate,
        decimal? purchaseCost,
        DateOnly? warrantyExpiry,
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
        Description = description;
        PurchaseDate = purchaseDate;
        PurchaseCost = purchaseCost;
        WarrantyExpiry = warrantyExpiry;
        Notes = notes;
    }

    public void AssignTo(Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            throw new ArgumentException("EmployeeId must be a non-empty Guid.", nameof(employeeId));

        if (Status == AssetStatus.Assigned)
            throw new AssetAlreadyAssignedException(employeeId);

        if (Status != AssetStatus.Available)
            throw new AssetNotAvailableException(employeeId);

        Status = AssetStatus.Assigned;
        AssignedToEmployeeId = employeeId;
    }

    public void SendToMaintenance()
    {
        // The one-active-assignment rule: an asset that is currently
        // checked out cannot be sent to maintenance. Force the caller to
        // close the active assignment first (via ReturnAssetHandler) so the
        // audit trail stays consistent.
        if (Status == AssetStatus.Assigned)
            throw new AssetNotAvailableException(
                "Cannot send an assigned asset to maintenance; return it first.");

        if (Status == AssetStatus.UnderMaintenance)
            throw new AssetNotAvailableException();

        if (Status == AssetStatus.Retired || Status == AssetStatus.Disposed)
            throw new InvalidStatusTransitionException();

        Status = AssetStatus.UnderMaintenance;
    }


    public void Dispose()
    {

        if (Status == AssetStatus.Disposed || Status == AssetStatus.Available)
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
        AssignedToEmployeeId = null;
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