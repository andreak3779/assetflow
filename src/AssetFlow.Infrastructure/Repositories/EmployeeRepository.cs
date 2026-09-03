using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AssetFlowDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public EmployeeRepository(AssetFlowDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Employees.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetDirectReportsAsync(Guid managerId, CancellationToken cancellationToken = default)
        => await _db.Employees
            .Where(e => e.ManagerId == managerId)
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, int>> GetCountByDepartmentAsync(
        CancellationToken cancellationToken = default)
    {
        // P3.1.c: per-department Count + Task.WhenAll. Same Cosmos-friendly
        // pattern as IAssetRepository.GetCountByStatusAsync (P0.0.7) —
        // GROUP BY translations across partitions are not reliable.
        //
        // First fetch the distinct department ids in use (skip employees
        // with null DepartmentId — they belong to no department). Then
        // fan out one Count per dept in parallel.
        var deptIds = await _db.Employees
            .Where(e => e.DepartmentId != null)
            .Select(e => e.DepartmentId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (deptIds.Count == 0)
            return new Dictionary<Guid, int>();

        var tasks = deptIds
            .Select(id => (DeptId: id, Count: _db.Employees
                .CountAsync(e => e.DepartmentId == id, cancellationToken)))
            .ToArray();
        var counts = await Task.WhenAll(tasks.Select(t => t.Count));

        var result = new Dictionary<Guid, int>(deptIds.Count);
        for (var i = 0; i < deptIds.Count; i++)
            result[deptIds[i]] = counts[i];
        return result;
    }

    public async Task<Employee?> GetByUserIdAsync(
        string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId)) return null;

        // P3.2: cross-store lookup. ApplicationUser lives on the Identity
        // DbContext (SQLite per P1.1 split); Employee lives on the
        // domain DbContext (Cosmos). The link is ApplicationUser.EmployeeId.
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !user.EmployeeId.HasValue)
            return null;

        return await _db.Employees
            .FirstOrDefaultAsync(e => e.Id == user.EmployeeId.Value, cancellationToken);
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
        => await _db.Employees.AddAsync(employee, cancellationToken);

    public void Update(Employee employee) => _db.Employees.Update(employee);
}