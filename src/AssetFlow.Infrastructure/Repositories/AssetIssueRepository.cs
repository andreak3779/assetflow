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

    public Task<int> GetOpenCountAsync(CancellationToken cancellationToken = default)
        => _db.AssetIssues.CountAsync(
            i => i.Status != AssetIssueStatus.Closed
              && i.Status != AssetIssueStatus.Resolved,
            cancellationToken);

    public async Task AddAsync(AssetIssue issue, CancellationToken cancellationToken = default)
        => await _db.AssetIssues.AddAsync(issue, cancellationToken);

    public void Update(AssetIssue issue) => _db.AssetIssues.Update(issue);
}