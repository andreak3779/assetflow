using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeAssetAssignmentRepository : IAssetAssignmentRepository
{
    private readonly List<AssetAssignment> _store = new();

    public Task<AssetAssignment?> GetActiveByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.AssetId == assetId && a.IsActive));

    public Task<IReadOnlyList<AssetAssignment>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AssetAssignment>>(
            _store.Where(a => a.AssetId == assetId).ToList());

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_store.Count(a => a.IsActive));

    public Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdsAsync(
        IEnumerable<Guid> employeeIds, CancellationToken cancellationToken = default)
    {
        var ids = employeeIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<AssetAssignment>>(
            _store.Where(a => a.IsActive && ids.Contains(a.EmployeeId))
                  .OrderByDescending(a => a.AssignedAt)
                  .ToList());
    }

    public Task<IReadOnlyDictionary<Guid, int>> GetActiveCountsByEmployeeIdsAsync(
        IEnumerable<Guid> employeeIds, CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<Guid, int> result = employeeIds
            .Distinct()
            .ToDictionary(id => id, id => _store.Count(a => a.IsActive && a.EmployeeId == id));
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdAsync(
        Guid employeeId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AssetAssignment> result = _store
            .Where(a => a.IsActive && a.EmployeeId == employeeId)
            .OrderByDescending(a => a.AssignedAt)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<AssetAssignment>> GetAllActiveAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AssetAssignment> result = _store
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.AssignedAt)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
    {
        _store.Add(assignment);
        return Task.CompletedTask;
    }

    public void Update(AssetAssignment assignment)
    {
        // Reference already in store — mutations are visible to all readers.
    }

    public IReadOnlyList<AssetAssignment> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
