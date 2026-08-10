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

    public Task<int> GetOpenCountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_store.Count(i =>
            i.Status != AssetIssueStatus.Closed &&
            i.Status != AssetIssueStatus.Resolved));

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
