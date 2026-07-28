using AssetFlow.Application.Abstractions;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

/// <summary>
/// EF Core-backed implementation of <see cref="IUnitOfWork"/>.
/// Wraps the <see cref="AssetFlowDbContext"/> and exposes its
/// DbSets as the repository abstractions defined in Application.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AssetFlowDbContext _dbContext;

    public UnitOfWork(AssetFlowDbContext dbContext)
    {
        _dbContext = dbContext;
        Assets = new AssetRepository(_dbContext);
        AssetAssignments = new AssetAssignmentRepository(_dbContext);
        Employees = new EmployeeRepository(_dbContext);
        Vendors = new VendorRepository(_dbContext);
        Categories = new CategoryRepository(_dbContext);
        Departments = new DepartmentRepository(_dbContext);
        MaintenanceRecords = new MaintenanceRecordRepository(_dbContext);
        AssetIssues = new AssetIssueRepository(_dbContext);
    }

    public IAssetRepository Assets { get; }
    public IAssetAssignmentRepository AssetAssignments { get; }
    public IEmployeeRepository Employees { get; }
    public IVendorRepository Vendors { get; }
    public ICategoryRepository Categories { get; }
    public IDepartmentRepository Departments { get; }
    public IMaintenanceRecordRepository MaintenanceRecords { get; }
    public IAssetIssueRepository AssetIssues { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _dbContext.SaveChangesAsync(cancellationToken);

    public void Dispose()
        => _dbContext.Dispose();
}