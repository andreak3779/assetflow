using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeEmployeeRepository : IEmployeeRepository
{
    private readonly List<Employee> _store = new();

    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Employee>>(_store.ToList());

    public Task<IReadOnlyList<Employee>> GetDirectReportsAsync(Guid managerId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Employee>>(
            _store.Where(e => e.ManagerId == managerId)
                  .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                  .ToList());

    public Task<IReadOnlyDictionary<Guid, int>> GetCountByDepartmentAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<Guid, int> result = _store
            .Where(e => e.DepartmentId.HasValue)
            .GroupBy(e => e.DepartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        return Task.FromResult(result);
    }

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
