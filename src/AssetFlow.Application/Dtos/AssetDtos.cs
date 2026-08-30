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
/// Detailed asset representation for single-asset views (includes the
/// full assignment / maintenance / issue history).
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
    string? Notes);