using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeAssetIssueRepository : IAssetIssueRepository
{
    private readonly List<AssetIssue> _store = new();

    public Task<AssetIssue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(i => i.Id == id));

    public Task<IReadOnlyList<AssetIssue>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AssetIssue>>(
            _store.Where(i => i.AssetId == assetId).ToList());

    public Task<IReadOnlyList<AssetIssue>> GetByAssetIdAndStatusAsync(
        Guid assetId,
        AssetIssueStatus status,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AssetIssue>>(
            _store.Where(i => i.AssetId == assetId && i.Status == status).ToList());

    public Task<IReadOnlyList<AssetIssue>> GetAllAsync(
        AssetIssueStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var q = _store.AsEnumerable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        return Task.FromResult<IReadOnlyList<AssetIssue>>(q.ToList());
    }

    public Task<IReadOnlyList<AssetIssue>> GetFilteredPagedAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = _store.AsEnumerable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (assetId.HasValue) q = q.Where(i => i.AssetId == assetId.Value);
        var items = q
            .OrderByDescending(i => i.ReportedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return Task.FromResult<IReadOnlyList<AssetIssue>>(items);
    }

    public Task<int> GetFilteredCountAsync(
        AssetIssueStatus? status,
        Guid? assetId,
        CancellationToken cancellationToken = default)
    {
        var q = _store.AsEnumerable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (assetId.HasValue) q = q.Where(i => i.AssetId == assetId.Value);
        return Task.FromResult(q.Count());
    }

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_store.Count(i =>
            i.Status != AssetIssueStatus.Closed &&
            i.Status != AssetIssueStatus.Resolved));

    public Task<int> GetActiveCountByReporterIdsAsync(
        IReadOnlyCollection<Guid> reporterIds, CancellationToken cancellationToken = default)
    {
        if (reporterIds.Count == 0) return Task.FromResult(0);
        var set = reporterIds.ToHashSet();
        return Task.FromResult(_store.Count(i =>
            i.Status != AssetIssueStatus.Closed &&
            i.Status != AssetIssueStatus.Resolved &&
            set.Contains(i.ReportedByEmployeeId)));
    }

    public Task AddAsync(AssetIssue issue, CancellationToken cancellationToken = default)
    {
        _store.Add(issue);
        return Task.CompletedTask;
    }

    public void Update(AssetIssue issue)
    {
        // Reference already in store.
    }

    public IReadOnlyList<AssetIssue> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
