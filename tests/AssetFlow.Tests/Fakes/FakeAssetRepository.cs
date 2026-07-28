using AssetFlow.Domain.Entities;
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

    public Task<IReadOnlyList<Asset>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var items = _store
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return Task.FromResult<IReadOnlyList<Asset>>(items);
    }

    public Task<bool> TagExistsAsync(AssetTag tag, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.Any(a => a.Tag.Value == tag.Value));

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
