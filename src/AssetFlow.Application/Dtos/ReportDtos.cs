namespace AssetFlow.Application.Dtos;

/// <summary>
/// P3.1.a: assets-by-status report. One row per <c>AssetStatus</c> enum
/// value (including zero-count statuses, so the bar chart renders a
/// complete legend rather than going dark on missing data).
/// </summary>
public record AssetsByStatusReportDto(
    IReadOnlyList<AssetsByStatusRowDto> Rows);

public record AssetsByStatusRowDto(
    string Status,
    int Count);

/// <summary>
/// P3.1.b: warranty-expiring report. Only <c>Available</c> assets whose
/// <c>WarrantyExpiry</c> falls between today (UTC) and today +
/// <c>WithinDays</c> inclusive. Ordered by expiry ascending.
/// </summary>
public record WarrantyExpiringReportDto(
    int WithinDays,
    IReadOnlyList<WarrantyExpiringRowDto> Rows);

public record WarrantyExpiringRowDto(
    Guid AssetId,
    string AssetTag,
    string AssetName,
    DateOnly WarrantyExpiry,
    /// <summary>
    /// Days until expiry, derived in the handler from the
    /// <c>IDateTimeProvider</c>-supplied "today". The UI can rely on
    /// this rather than re-deriving from a client clock.
    /// </summary>
    int DaysUntilExpiry);
