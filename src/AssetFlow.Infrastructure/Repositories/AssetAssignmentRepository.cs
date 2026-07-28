using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class AssetAssignmentRepository : IAssetAssignmentRepository
{
    private readonly AssetFlowDbContext _db;

    public AssetAssignmentRepository(AssetFlowDbContext db)
    {
        _db = db;
    }

    public async Task<AssetAssignment?> GetActiveByAssetIdAsync(
        Guid assetId, CancellationToken cancellationToken = default)
        => await _db.AssetAssignments
            .FirstOrDefaultAsync(a => a.AssetId == assetId && a.ReturnedAt == null, cancellationToken);

    public async Task<IReadOnlyList<AssetAssignment>> GetByAssetIdAsync(
        Guid assetId, CancellationToken cancellationToken = default)
        => await _db.AssetAssignments
            .Where(a => a.AssetId == assetId)
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync(cancellationToken);

    public async Task<AssetAssignment?> GetActiveByEmployeeIdAsync(
        Guid employeeId, CancellationToken cancellationToken = default)
        => await _db.AssetAssignments
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.ReturnedAt == null, cancellationToken);

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
        => _db.AssetAssignments.CountAsync(a => a.ReturnedAt == null, cancellationToken);

    public async Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
        => await _db.AssetAssignments.AddAsync(assignment, cancellationToken);

    public void Update(AssetAssignment assignment)
        => _db.AssetAssignments.Update(assignment);
}