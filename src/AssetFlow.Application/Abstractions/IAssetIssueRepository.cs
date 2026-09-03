using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Abstractions;

public interface IAssetIssueRepository
{
    Task<AssetIssue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetByAssetIdAndStatusAsync(
        Guid assetId,
        AssetIssueStatus status,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetAllAsync(
        AssetIssueStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single page of issues, optionally filtered by status and
    /// asset id, with both <c>Skip</c> and <c>Take</c> pushed into the
    /// repository so the handler doesn't materialise the full result set
    /// in memory (bug #6). Pair with <see cref="GetFilteredCountAsync"/>
    /// to populate <c>TotalCount</c> on the page envelope.
    /// </summary>
    Task<IReadOnlyList<AssetIssue>> GetFilteredPagedAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the total count of issues matching the same filter as
    /// <see cref="GetFilteredPagedAsync"/>. Used to compute
    /// <c>TotalCount</c> / <c>TotalPages</c> on the paged result envelope.
    /// </summary>
    Task<int> GetFilteredCountAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts issues that are still being worked on: <c>Open</c> or
    /// <c>InProgress</c>. Excludes <c>Resolved</c> and <c>Closed</c>.
    /// Renamed from <c>GetOpenCountAsync</c> (bug #5) to match the actual
    /// filter behaviour — the old name suggested it only counted <c>Open</c>.
    /// </summary>
    Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// P3.2: counts <c>Open</c> or <c>InProgress</c> issues whose
    /// <c>ReportedByEmployeeId</c> is in <paramref name="reporterIds"/>.
    /// Used by the dashboard handler's role-scoped path (Manager's
    /// "team" scope, Employee's "self" scope).
    /// </summary>
    Task<int> GetActiveCountByReporterIdsAsync(
        IReadOnlyCollection<Guid> reporterIds, CancellationToken cancellationToken = default);
    Task AddAsync(AssetIssue issue, CancellationToken cancellationToken = default);
    void Update(AssetIssue issue);
}
