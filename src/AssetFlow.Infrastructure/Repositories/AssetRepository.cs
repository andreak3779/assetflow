using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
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

    public async Task<bool> TagExistsAsync(AssetTag tag, CancellationToken cancellationToken = default)
        => await _db.Assets.AnyAsync(a => a.Tag.Value == tag.Value, cancellationToken);

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
        => await _db.Assets.AddAsync(asset, cancellationToken);

    public void Update(Asset asset)
        => _db.Assets.Update(asset);
}