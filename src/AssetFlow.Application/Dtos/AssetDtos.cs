using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Dtos;

/// <summary>
/// Lightweight asset representation for list views.
/// </summary>
public record AssetDto(
    Guid Id,
    string Tag,
    string Name,
    AssetStatus Status,
    Guid CategoryId,
    Guid? VendorId);

/// <summary>
/// Detailed asset representation for single-asset views. Includes the
/// currently-active assignment (if any) and the most recent assignment
/// history (capped at 5) so the UI can render the detail page in one
/// round-trip. Maintenance / issue history is loaded separately.
/// </summary>
public record AssetDetailDto(
    Guid Id,
    string Tag,
    string Name,
    AssetStatus Status,
    Guid CategoryId,
    Guid? VendorId,
    string? SerialNumber,
    string? Model,
    string? Description,
    DateTimeOffset? PurchaseDate,
    decimal? PurchaseCost,
    DateOnly? WarrantyExpiry,
    string? Notes,
    AssetAssignmentDto? ActiveAssignment,
    IReadOnlyList<AssetAssignmentDto> RecentAssignments);