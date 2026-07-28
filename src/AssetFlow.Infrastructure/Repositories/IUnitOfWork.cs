namespace AssetFlow.Infrastructure.Repositories;

public interface IUnitOfWork
{
    IAssetRepository Assets { get; }
    IAssetAssignmentRepository AssetAssignments { get; }
    IEmployeeRepository Employees { get; }
    IVendorRepository Vendors { get; }
    ICategoryRepository Categories { get; }
    IMaintenanceRecordRepository MaintenanceRecords { get; }
    IAssetIssueRepository AssetIssues { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
