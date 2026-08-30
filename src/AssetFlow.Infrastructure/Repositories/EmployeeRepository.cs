using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AssetFlowDbContext _db;

    public EmployeeRepository(AssetFlowDbContext db) => _db = db;

    public async Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Employees.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetDirectReportsAsync(Guid managerId, CancellationToken cancellationToken = default)
        => await _db.Employees
            .Where(e => e.ManagerId == managerId)
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
        => await _db.Employees.AddAsync(employee, cancellationToken);

    public void Update(Employee employee) => _db.Employees.Update(employee);
}