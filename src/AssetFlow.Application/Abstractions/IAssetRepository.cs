using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;

namespace AssetFlow.Application.Abstractions;

public interface IAssetRepository
{
    Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Asset?> GetByTagAsync(AssetTag tag, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Asset>> GetFilteredPagedAsync(
        AssetStatus? status,
        Guid? categoryId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<int> GetFilteredCountAsync(
        AssetStatus? status,
        Guid? categoryId,
        CancellationToken cancellationToken = default);
    Task<bool> TagExistsAsync(AssetTag tag, CancellationToken cancellationToken = default);
    Task<Dictionary<AssetStatus, int>> GetCountByStatusAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Returns per-status counts for the assets currently assigned to any
    /// employee in <paramref name="employeeIds"/>. Powers the dashboard's
    /// role-scoped path (<c>scope = "team"</c> / <c>scope = "self"</c>),
    /// where the four summary cards must report truthfully rather than
    /// reusing the single "distinct assets held" number for every card.
    ///
    /// Only assets with an <em>active</em> assignment (a returned asset is
    /// back in inventory and is not attributable to the scope) are
    /// counted. Every <see cref="AssetStatus"/> value is present in the
    /// returned map, seeded with 0, so callers can read any status
    /// without a null check.
    /// </summary>
    Task<Dictionary<AssetStatus, int>> GetCountByStatusForAssignedAssetsAsync(
        IEnumerable<Guid> employeeIds,
        CancellationToken cancellationToken = default);
    /// <summary>
    /// P3.1.b: returns assets whose <c>WarrantyExpiry</c> falls between
    /// <paramref name="today"/> and <paramref name="today"/> +
    /// <paramref name="withinDays"/> inclusive, ordered by expiry
    /// ascending. Only <c>Available</c> assets are reported —
    /// Retired/Disposed/Assigned/UnderMaintenance assets are sunk costs.
    /// A null <c>WarrantyExpiry</c> is silently skipped.
    /// </summary>
    Task<IReadOnlyList<Asset>> GetWarrantyExpiringAsync(
        DateOnly today,
        int withinDays,
        CancellationToken cancellationToken = default);
    Task AddAsync(Asset asset, CancellationToken cancellationToken = default);
    void Update(Asset asset);
}
