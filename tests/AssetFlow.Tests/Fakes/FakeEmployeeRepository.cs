using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeEmployeeRepository : IEmployeeRepository
{
    private readonly List<Employee> _store = new();

    /// <summary>
    /// P3.2 test seam: production wires ApplicationUser.EmployeeId
    /// (Identity) -> Employee.Id (Cosmos). Tests don't have an Identity
    /// store; populate this map to simulate "this user is linked to
    /// that employee". Tests that don't care about the link leave it
    /// empty; GetByUserIdAsync then returns null and the dashboard
    /// handler treats the caller as unscoped.
    /// </summary>
    public Dictionary<string, Guid> UserIdToEmployeeId { get; } = new();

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

    public Task<Employee?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId)) return Task.FromResult<Employee?>(null);
        if (!UserIdToEmployeeId.TryGetValue(userId, out var employeeId))
            return Task.FromResult<Employee?>(null);
        return Task.FromResult(_store.FirstOrDefault(e => e.Id == employeeId));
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
