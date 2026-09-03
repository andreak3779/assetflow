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
        => await _db.AssetIssues
            .Where(i => i.AssetId == assetId)
            .OrderByDescending(i => i.ReportedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetIssue>> GetByAssetIdAndStatusAsync(
        Guid assetId,
        AssetIssueStatus status,
        CancellationToken cancellationToken = default)
        => await _db.AssetIssues
            .Where(i => i.AssetId == assetId && i.Status == status)
            .OrderByDescending(i => i.ReportedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetIssue>> GetAllAsync(
        AssetIssueStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var q = _db.AssetIssues.AsQueryable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        return await q.OrderByDescending(i => i.ReportedAt).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AssetIssue>> GetFilteredPagedAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // The Cosmos EF provider translates this Where + OrderBy + Skip + Take
        // combination into a single SQL-like query with offset/limit. The
        // handler used to load every matching row into memory before paging
        // (bug #6); the filter and the paging now both happen in the store.
        var q = _db.AssetIssues.AsQueryable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (assetId.HasValue) q = q.Where(i => i.AssetId == assetId.Value);
        return await q
            .OrderByDescending(i => i.ReportedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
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