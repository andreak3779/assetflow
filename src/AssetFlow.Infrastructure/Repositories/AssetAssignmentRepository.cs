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

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
        => _db.AssetAssignments.CountAsync(a => a.ReturnedAt == null, cancellationToken);

    public async Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdsAsync(
        IEnumerable<Guid> employeeIds, CancellationToken cancellationToken = default)
    {
        // Materialise the ids once — the LINQ Contains translation for
        // Cosmos uses a single IN expression, which the provider
        // supports, but only on a local collection.
        var ids = employeeIds.ToList();
        if (ids.Count == 0)
            return Array.Empty<AssetAssignment>();

        return await _db.AssetAssignments
            .Where(a => a.ReturnedAt == null && ids.Contains(a.EmployeeId))
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetActiveCountsByEmployeeIdsAsync(
        IEnumerable<Guid> employeeIds, CancellationToken cancellationToken = default)
    {
        // P3.1.c: per-employee Count + Task.WhenAll. Same Cosmos-friendly
        // pattern as the GetCountByStatusAsync fan-out. Each id becomes
        // one round-trip; the join with Departments happens in the handler
        // once both this map and GetCountByDepartmentAsync are available.
        var ids = employeeIds.ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, int>();

        var tasks = ids
            .Select(id => (EmpId: id, Count: _db.AssetAssignments
                .CountAsync(a => a.ReturnedAt == null && a.EmployeeId == id, cancellationToken)))
            .ToArray();
        var counts = await Task.WhenAll(tasks.Select(t => t.Count));

        var result = new Dictionary<Guid, int>(ids.Count);
        for (var i = 0; i < ids.Count; i++)
            result[ids[i]] = counts[i];
        return result;
    }

    public async Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
        => await _db.AssetAssignments.AddAsync(assignment, cancellationToken);

    public void Update(AssetAssignment assignment)
        => _db.AssetAssignments.Update(assignment);
}