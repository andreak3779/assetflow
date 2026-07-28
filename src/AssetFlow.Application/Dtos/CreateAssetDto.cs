namespace AssetFlow.Application.Dtos;

/// <summary>
/// Request DTO for creating a new asset.
/// </summary>
/// <param name="Tag">Human-friendly inventory tag, e.g. <c>AST-00001</c>.</param>
/// <param name="Name">Display name for the asset.</param>
/// <param name="CategoryId">Category the asset belongs to.</param>
/// <param name="VendorId">Optional vendor.</param>
/// <param name="SerialNumber">Optional serial number.</param>
/// <param name="Model">Optional model designation.</param>
/// <param name="PurchaseDate">Optional purchase date.</param>
/// <param name="WarrantyExpiresAt">Optional warranty expiry.</param>
/// <param name="Notes">Optional free-form notes.</param>
public record CreateAssetDto(
    string Tag,
    string Name,
    Guid CategoryId,
    Guid? VendorId,
    string? SerialNumber,
    string? Model,
    DateTimeOffset? PurchaseDate,
    DateTimeOffset? WarrantyExpiresAt,
    string? Notes);