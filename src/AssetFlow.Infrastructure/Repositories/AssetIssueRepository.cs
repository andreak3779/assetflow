using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class AssetIssueRepository : IAssetIssueRepository
{
    private readonly AssetFlowDbContext _db;

    public AssetIssueRepository(AssetFlowDbContext db) => _db = db;

    public async Task<AssetIssue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.AssetIssues.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AssetIssue>> GetByAssetIdAsync(
        Guid assetId, CancellationToken cancellationToken = default)
    {
        // OrderBy in memory — see GetFilteredPagedAsync comment.
        var rows = await _db.AssetIssues
            .Where(i => i.AssetId == assetId)
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(i => i.ReportedAt).ToList();
    }

    public async Task<IReadOnlyList<AssetIssue>> GetByAssetIdAndStatusAsync(
        Guid assetId,
        AssetIssueStatus status,
        CancellationToken cancellationToken = default)
    {
        // OrderBy in memory — see GetFilteredPagedAsync comment.
        var rows = await _db.AssetIssues
            .Where(i => i.AssetId == assetId && i.Status == status)
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(i => i.ReportedAt).ToList();
    }

    public async Task<IReadOnlyList<AssetIssue>> GetAllAsync(
        AssetIssueStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        // OrderBy in memory — see GetFilteredPagedAsync comment.
        var q = _db.AssetIssues.AsQueryable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        var rows = await q.ToListAsync(cancellationToken);
        return rows.OrderByDescending(i => i.ReportedAt).ToList();
    }

    public async Task<IReadOnlyList<AssetIssue>> GetFilteredPagedAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Where + paging happen at the store. The order, however, is
        // applied in memory because the Cosmos EF provider and SQLite
        // disagree on DateTimeOffset in ORDER BY: Cosmos handles it
        // fine, SQLite throws NotSupportedException (same pattern as
        // AssetAssignmentRepository.GetActiveByEmployeeIdsAsync, P3.4 /
        // C7). Issues are a low-volume table in this app, so the
        // in-memory order is acceptable; if it ever isn't, the fix is
        // to add a database-generated `RowKey` and order on that.
        var q = _db.AssetIssues.AsQueryable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (assetId.HasValue) q = q.Where(i => i.AssetId == assetId.Value);

        var rows = await q.ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(i => i.ReportedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }

    public Task<int> GetFilteredCountAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        CancellationToken cancellationToken = default)
    {
        var q = _db.AssetIssues.AsQueryable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (assetId.HasValue) q = q.Where(i => i.AssetId == assetId.Value);
        return q.CountAsync(cancellationToken);
    }

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
        => _db.AssetIssues.CountAsync(
            i => i.Status != AssetIssueStatus.Closed
              && i.Status != AssetIssueStatus.Resolved,
            cancellationToken);

    public Task<int> GetActiveCountByReporterIdsAsync(
        IReadOnlyCollection<Guid> reporterIds, CancellationToken cancellationToken = default)
    {
        if (reporterIds.Count == 0) return Task.FromResult(0);
        return _db.AssetIssues.CountAsync(
            i => i.Status != AssetIssueStatus.Closed
              && i.Status != AssetIssueStatus.Resolved
              && reporterIds.Contains(i.ReportedByEmployeeId),
            cancellationToken);
    }

    public async Task AddAsync(AssetIssue issue, CancellationToken cancellationToken = default)
        => await _db.AssetIssues.AddAsync(issue, cancellationToken);

    public void Update(AssetIssue issue) => _db.AssetIssues.Update(issue);
}