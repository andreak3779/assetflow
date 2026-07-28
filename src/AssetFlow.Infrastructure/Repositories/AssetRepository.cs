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

    public async Task<IReadOnlyList<Asset>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var items = await _db.Assets
            .OrderBy(a => a.Tag.Value)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return items;
    }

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
        // Project in SQL: group by Status, count. EF Core 10 translates this to a single
        // GROUP BY query. We seed every enum value with 0 so consumers always see all keys.
        var groups = await _db.Assets
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<AssetStatus, int>();
        foreach (AssetStatus status in Enum.GetValues<AssetStatus>())
            result[status] = 0;
        foreach (var g in groups)
            result[g.Status] = g.Count;
        return result;
    }

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
        => await _db.Assets.AddAsync(asset, cancellationToken);

    public void Update(Asset asset)
        => _db.Assets.Update(asset);
}