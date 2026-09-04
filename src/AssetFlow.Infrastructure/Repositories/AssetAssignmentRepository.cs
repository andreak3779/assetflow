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
    {
        // P0.0.7: SQLite cannot translate ORDER BY on DateTimeOffset, so we
        // fetch un-ordered then sort in memory. Cosmos handles ORDER BY
        // natively, but the in-memory sort is cheap and consistent across
        // providers — and it keeps the query result stable for paging.
        var rows = await _db.AssetAssignments
            .Where(a => a.AssetId == assetId)
            .ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(a => a.AssignedAt)
            .ToList();
    }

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

        // P3.4 / C7: we used to OrderByDescending(a => a.AssignedAt) at
        // the SQL store. SQLite can't translate DateTimeOffset in ORDER
        // BY, so the query failed at runtime. Order in-memory — the
        // per-team/per-employee list is bounded (single-team or single-
        // employee queries), so the cost is negligible. Cosmos is fine
        // with the in-memory order too (the rows already came back).
        var rows = await _db.AssetAssignments
            .Where(a => a.ReturnedAt == null && ids.Contains(a.EmployeeId))
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(a => a.AssignedAt).ToList();
    }

    public async Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdAsync(
        Guid employeeId, CancellationToken cancellationToken = default)
    {
        // Single-employee shape of GetActiveByEmployeeIdsAsync — avoids
        // the list round-trip for the caller's own assignments. P3.4 / C7.
        // Ordered in-memory (see GetActiveByEmployeeIdsAsync comment).
        var rows = await _db.AssetAssignments
            .Where(a => a.ReturnedAt == null && a.EmployeeId == employeeId)
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(a => a.AssignedAt).ToList();
    }

    public async Task<IReadOnlyList<AssetAssignment>> GetAllActiveAsync(
        CancellationToken cancellationToken = default)
    {
        // P3.4 / C7: every active assignment across the whole org.
        // Used by the Admin/Auditor `GET /api/assignments` endpoint.
        // Ordered in-memory (see GetActiveByEmployeeIdsAsync comment).
        var rows = await _db.AssetAssignments
            .Where(a => a.ReturnedAt == null)
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(a => a.AssignedAt).ToList();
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