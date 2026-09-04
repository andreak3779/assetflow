using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler that returns a single asset's full detail by id.
/// Returns <c>null</c> when the asset does not exist.
///
/// In addition to the asset's own columns, the response is enriched
/// with:
///   - <c>ActiveAssignment</c> — the currently-open assignment, if any.
///   - <c>RecentAssignments</c> — the most recent 5 assignments
///     (active + returned) so the UI can render a mini history without a
///     second round-trip.
///
/// Maintenance / issue history is *not* included here; the detail page
/// loads those via dedicated endpoints to keep this DTO bounded.
/// </summary>
public class GetAssetByIdHandler : IRequestHandler<GetAssetByIdQuery, AssetDetailDto?>
{
    /// <summary>Max number of recent assignments to embed in the detail DTO.</summary>
    public const int RecentAssignmentLimit = 5;

    private readonly IUnitOfWork _uow;

    public GetAssetByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AssetDetailDto?> Handle(
        GetAssetByIdQuery request, CancellationToken cancellationToken)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken);
        if (asset is null) return null;

        var activeAssignment = await _uow.AssetAssignments.GetActiveByAssetIdAsync(
            asset.Id, cancellationToken);

        var allAssignments = await _uow.AssetAssignments.GetByAssetIdAsync(
            asset.Id, cancellationToken);

        // Stable order: most recent first. The repository returns a list
        // ordered by AssignedAt desc (in-memory where the SQL dialect
        // can't sort DateTimeOffset — see P0.0.7 notes).
        var recentAssignments = allAssignments
            .OrderByDescending(a => a.AssignedAt)
            .Take(RecentAssignmentLimit)
            .Select(MapAssignment)
            .ToList();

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
            Notes: asset.Notes,
            ActiveAssignment: activeAssignment is null ? null : MapAssignment(activeAssignment),
            RecentAssignments: recentAssignments);
    }

    private static AssetAssignmentDto MapAssignment(Domain.Entities.AssetAssignment a) =>
        new(
            Id: a.Id,
            AssetId: a.AssetId,
            EmployeeId: a.EmployeeId,
            AssignedByUserId: a.AssignedByUserId,
            AssignedAt: a.AssignedAt,
            ReturnedAt: a.ReturnedAt,
            ReturnedByUserId: a.ReturnedByUserId,
            Notes: a.Notes,
            IsActive: a.ReturnedAt is null);
}