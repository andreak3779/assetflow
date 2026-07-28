using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeEmployeeRepository : IEmployeeRepository
{
    private readonly List<Employee> _store = new();

    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(e => e.EmployeeID == id));

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Employee>>(_store.ToList());

    public Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        _store.Add(employee);
        return Task.CompletedTask;
    }

    public void Update(Employee employee)
    {
        // Reference already in store.
    }

    public IReadOnlyList<Employee> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
