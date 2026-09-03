using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class MaintenanceRecordRepository : IMaintenanceRecordRepository
{
    private readonly AssetFlowDbContext _db;

    public MaintenanceRecordRepository(AssetFlowDbContext db) => _db = db;

    public async Task<MaintenanceRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.MaintenanceRecords.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MaintenanceRecord>> GetByAssetIdAsync(
        Guid assetId, CancellationToken cancellationToken = default)
        => await _db.MaintenanceRecords
            .Where(r => r.AssetId == assetId)
            .OrderByDescending(r => r.ScheduledDate)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(MaintenanceRecord record, CancellationToken cancellationToken = default)
        => await _db.MaintenanceRecords.AddAsync(record, cancellationToken);

    public void Update(MaintenanceRecord record) => _db.MaintenanceRecords.Update(record);
}