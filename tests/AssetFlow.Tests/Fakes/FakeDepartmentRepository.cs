using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeDepartmentRepository : IDepartmentRepository
{
    private readonly List<Department> _store = new();

    public Task<Department?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(d => d.Id == id));

    public Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Department>>(_store.ToList());

    public Task AddAsync(Department department, CancellationToken cancellationToken = default)
    {
        _store.Add(department);
        return Task.CompletedTask;
    }

    public void Update(Department department)
    {
        // Reference already in store.
    }

    public IReadOnlyList<Department> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
