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

    public Task<AssetAssignment?> GetActiveByEmployeeIdAsync(Guid employeeId, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(a => a.EmployeeId == employeeId && a.IsActive));

    public Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_store.Count(a => a.IsActive));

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
