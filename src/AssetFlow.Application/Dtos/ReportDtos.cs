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
