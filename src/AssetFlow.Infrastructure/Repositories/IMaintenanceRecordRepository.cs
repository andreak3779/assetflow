using AssetFlow.Domain.Entities;

namespace AssetFlow.Infrastructure.Repositories;

public interface IMaintenanceRecordRepository
{
    Task<MaintenanceRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MaintenanceRecord>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task AddAsync(MaintenanceRecord record, CancellationToken cancellationToken = default);
    void Update(MaintenanceRecord record);
}
