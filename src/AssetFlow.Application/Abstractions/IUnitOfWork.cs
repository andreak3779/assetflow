namespace AssetFlow.Application.Abstractions;

public interface IUnitOfWork
{
    IAssetRepository Assets { get; }
    IAssetAssignmentRepository AssetAssignments { get; }
    IEmployeeRepository Employees { get; }
    IVendorRepository Vendors { get; }
    ICategoryRepository Categories { get; }
    IDepartmentRepository Departments { get; }
    IMaintenanceRecordRepository MaintenanceRecords { get; }
    IAssetIssueRepository AssetIssues { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
