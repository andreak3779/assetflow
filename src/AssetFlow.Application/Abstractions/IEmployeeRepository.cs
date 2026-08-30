using AssetFlow.Domain.Entities;

namespace AssetFlow.Application.Abstractions;

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Returns the employees whose <c>ManagerId</c> equals
    /// <paramref name="managerId"/> — the direct reports of one manager.
    /// Empty when the manager has no direct reports or doesn't exist.
    /// P2.5: powers <c>GetTeamAssignmentsHandler</c> ("show me the
    /// active assignments for everyone who reports to me").
    /// </summary>
    Task<IReadOnlyList<Employee>> GetDirectReportsAsync(Guid managerId, CancellationToken cancellationToken = default);
    Task AddAsync(Employee employee, CancellationToken cancellationToken = default);
    void Update(Employee employee);
}
