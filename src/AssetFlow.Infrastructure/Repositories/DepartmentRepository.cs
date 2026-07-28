using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly AssetFlowDbContext _db;

    public DepartmentRepository(AssetFlowDbContext db) => _db = db;

    public async Task<Department?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Departments.OrderBy(d => d.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(Department department, CancellationToken cancellationToken = default)
        => await _db.Departments.AddAsync(department, cancellationToken);

    public void Update(Department department) => _db.Departments.Update(department);
}