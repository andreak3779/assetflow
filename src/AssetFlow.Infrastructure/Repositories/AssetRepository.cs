using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class AssetRepository : IAssetRepository
{
    private readonly AssetFlowDbContext _db;

    public AssetRepository(AssetFlowDbContext db)
    {
        _db = db;
    }

    public async Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.Assets.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<Asset?> GetByTagAsync(AssetTag tag, CancellationToken cancellationToken = default)
        => await _db.Assets.FirstOrDefaultAsync(a => a.Tag.Value == tag.Value, cancellationToken);

    public async Task<IReadOnlyList<Asset>> GetFilteredPagedAsync(
        AssetStatus? status,
        Guid? categoryId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = _db.Assets.AsQueryable();
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (categoryId.HasValue) q = q.Where(a => a.CategoryId == categoryId.Value);

        var items = await q
            .OrderBy(a => a.Tag.Value)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return items;
    }

    public async Task<int> GetFilteredCountAsync(
        AssetStatus? status,
        Guid? categoryId,
        CancellationToken cancellationToken = default)
    {
        var q = _db.Assets.AsQueryable();
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (categoryId.HasValue) q = q.Where(a => a.CategoryId == categoryId.Value);
        return await q.CountAsync(cancellationToken);
    }

    public async Task<bool> TagExistsAsync(AssetTag tag, CancellationToken cancellationToken = default)
        => await _db.Assets.AnyAsync(a => a.Tag.Value == tag.Value, cancellationToken);

    public async Task<Dictionary<AssetStatus, int>> GetCountByStatusAsync(CancellationToken cancellationToken = default)
    {
        // P0.0.7: replaced the GroupBy + Count translation with one Count query
        // per enum value, awaited in parallel. The Cosmos EF provider does
        // not reliably translate GROUP BY across partitions, but a per-status
        // Count(a => a.Status == X) compiles to a single-partition scan
        // against the `Assets` container (partitioned by /Id). Each enum
        // value becomes one round-trip; the dashboard is the only caller
        // and the asset count is small (dozens, not millions), so the
        // 5x parallel round-trips are the right trade-off.
        //
        // We seed every enum value with 0 so consumers always see all keys.
        var statuses = Enum.GetValues<AssetStatus>();
        var tasks = statuses
            .Select(s => (Status: s, Count: _db.Assets.CountAsync(a => a.Status == s, cancellationToken)))
            .ToArray();
        var counts = await Task.WhenAll(tasks.Select(t => t.Count));

        var result = new Dictionary<AssetStatus, int>(statuses.Length);
        for (var i = 0; i < statuses.Length; i++)
            result[statuses[i]] = counts[i];
        return result;
    }

    public async Task<Dictionary<AssetStatus, int>> GetCountByStatusForAssignedAssetsAsync(
        IEnumerable<Guid> employeeIds,
        CancellationToken cancellationToken = default)
    {
        var ids = employeeIds.ToList();
        if (ids.Count == 0)
            return SeedZeroCounts();

        // Two steps, because Cosmos has no referential integrity and the
        // EF provider won't translate a join between the AssetAssignments
        // and Assets containers into a single query.
        //
        // 1. Resolve the asset ids the scoped employees currently hold.
        //    Only active assignments count — a returned asset is back in
        //    inventory and is no longer attributable to the scope.
        var assetIds = await _db.AssetAssignments
            .Where(a => a.ReturnedAt == null && ids.Contains(a.EmployeeId))
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (assetIds.Count == 0)
            return SeedZeroCounts();

        // 2. Count the resolved assets per status. Same per-key Count +
        //    Task.WhenAll fan-out as GetCountByStatusAsync — the Cosmos
        //    provider does not reliably translate GROUP BY across
        //    partitions, but a per-status Count compiles to a single-
        //    partition scan against the `Assets` container (partitioned
        //    by /Id). The scoped set is small (one employee, or one
        //    team), so the parallel round-trips are cheap.
        var statuses = Enum.GetValues<AssetStatus>();
        var tasks = statuses
            .Select(s => (Status: s, Count: _db.Assets.CountAsync(
                a => assetIds.Contains(a.Id) && a.Status == s, cancellationToken)))
            .ToArray();
        var counts = await Task.WhenAll(tasks.Select(t => t.Count));

        var result = new Dictionary<AssetStatus, int>(statuses.Length);
        for (var i = 0; i < statuses.Length; i++)
            result[statuses[i]] = counts[i];
        return result;
    }

    /// <summary>
    /// An all-zero status map, so consumers always see every key even
    /// when the scope holds no assets.
    /// </summary>
    private static Dictionary<AssetStatus, int> SeedZeroCounts()
    {
        var result = new Dictionary<AssetStatus, int>();
        foreach (AssetStatus status in Enum.GetValues<AssetStatus>())
            result[status] = 0;
        return result;
    }

    public async Task<IReadOnlyList<Asset>> GetWarrantyExpiringAsync(
        DateOnly today, int withinDays, CancellationToken cancellationToken = default)
    {
        // P3.1.b: bounded forward-only window from the caller-supplied
        // "today" (the handler resolves it from IDateTimeProvider so tests
        // can advance the clock). Only Available assets — the report
        // surfaces upcoming / actionable risk, not sunk costs on
        // Retired/Disposed or Assigned/UnderMaintenance assets.
        var cutoff = today.AddDays(withinDays);

        return await _db.Assets
            .Where(a => a.WarrantyExpiry != null
                        && a.WarrantyExpiry >= today
                        && a.WarrantyExpiry <= cutoff
                        && a.Status == AssetStatus.Available)
            .OrderBy(a => a.WarrantyExpiry)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
        => await _db.Assets.AddAsync(asset, cancellationToken);

    public void Update(Asset asset)
        => _db.Assets.Update(asset);
}