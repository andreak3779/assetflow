using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeMaintenanceRecordRepository : IMaintenanceRecordRepository
{
    private readonly List<MaintenanceRecord> _store = new();

    public Task<MaintenanceRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(r => r.Id == id));

    public Task<IReadOnlyList<MaintenanceRecord>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MaintenanceRecord>>(
            _store.Where(r => r.AssetId == assetId).ToList());

    public Task AddAsync(MaintenanceRecord record, CancellationToken cancellationToken = default)
    {
        _store.Add(record);
        return Task.CompletedTask;
    }

    public void Update(MaintenanceRecord record)
    {
        // Reference already in store.
    }

    public IReadOnlyList<MaintenanceRecord> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
