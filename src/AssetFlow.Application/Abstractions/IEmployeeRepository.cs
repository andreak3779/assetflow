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
    /// <summary>
    /// P3.1.c: returns a department id → headcount map (employees with
    /// null <c>DepartmentId</c> are silently skipped — they belong to
    /// no department and won't appear in the assignments-by-department
    /// report). Departments with zero employees are absent from the
    /// map; callers default missing keys to 0. Per-dept Count +
    /// <c>Task.WhenAll</c> — same Cosmos-friendly pattern as
    /// <c>IAssetRepository.GetCountByStatusAsync</c> (P0.0.7).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> GetCountByDepartmentAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// P3.2: resolves the <see cref="Employee"/> linked to the given
    /// <c>ApplicationUser.Id</c>. Returns null if no link exists or
    /// the link points at a deleted employee. Cross-store by design —
    /// <c>ApplicationUser</c> lives on the Identity DbContext (SQLite,
    /// P1.1 split) and <c>Employee</c> lives on the domain DbContext
    /// (Cosmos). The Infrastructure implementation queries both.
    /// </summary>
    Task<Employee?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task AddAsync(Employee employee, CancellationToken cancellationToken = default);
    void Update(Employee employee);
}
