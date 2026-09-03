using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeAssetRepository : IAssetRepository
{
    private readonly List<Asset> _store = new();

    public Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.Id == id));

    public Task<Asset?> GetByTagAsync(AssetTag tag, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.Tag.Value == tag.Value));

    public Task<bool> TagExistsAsync(AssetTag tag, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.Any(a => a.Tag.Value == tag.Value));

    public Task<IReadOnlyList<Asset>> GetFilteredPagedAsync(
        AssetStatus? status,
        Guid? categoryId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = _store.AsQueryable();
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (categoryId.HasValue) q = q.Where(a => a.CategoryId == categoryId.Value);
        var items = q
            .OrderBy(a => a.Tag.Value)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return Task.FromResult<IReadOnlyList<Asset>>(items);
    }

    public Task<int> GetFilteredCountAsync(
        AssetStatus? status,
        Guid? categoryId,
        CancellationToken cancellationToken = default)
    {
        var q = _store.AsQueryable();
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (categoryId.HasValue) q = q.Where(a => a.CategoryId == categoryId.Value);
        return Task.FromResult(q.Count());
    }

    public Task<Dictionary<AssetStatus, int>> GetCountByStatusAsync(CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<AssetStatus, int>();
        foreach (AssetStatus status in Enum.GetValues<AssetStatus>())
            result[status] = _store.Count(a => a.Status == status);
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<Asset>> GetWarrantyExpiringAsync(
        DateOnly today, int withinDays, CancellationToken cancellationToken = default)
    {
        var cutoff = today.AddDays(withinDays);
        IReadOnlyList<Asset> rows = _store
            .Where(a => a.Status == AssetStatus.Available
                        && a.WarrantyExpiry.HasValue
                        && a.WarrantyExpiry.Value >= today
                        && a.WarrantyExpiry.Value <= cutoff)
            .OrderBy(a => a.WarrantyExpiry)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        _store.Add(asset);
        return Task.CompletedTask;
    }

    public void Update(Asset asset)
    {
        // In-memory store already contains the reference; mutations are visible.
        // This method exists so handlers can call it without conditional compilation.
    }

    // Test helper — inspect what was saved.
    public IReadOnlyList<Asset> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
