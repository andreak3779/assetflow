using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

/// <summary>
/// Hand-written in-memory Unit of Work. Use this in handler tests instead of Moq —
/// it lets us assert state changes (e.g. <see cref="SaveChangesCallCount"/>) deterministically.
/// </summary>
public class FakeUnitOfWork : IUnitOfWork
{
    public FakeAssetRepository Assets { get; } = new();
    public FakeAssetAssignmentRepository AssetAssignments { get; } = new();
    public FakeEmployeeRepository Employees { get; } = new();
    public FakeVendorRepository Vendors { get; } = new();
    public FakeCategoryRepository Categories { get; } = new();
    public FakeDepartmentRepository Departments { get; } = new();
    public FakeMaintenanceRecordRepository MaintenanceRecords { get; } = new();
    public FakeAssetIssueRepository AssetIssues { get; } = new();

    // Explicit interface implementations — expose the fakes through the interface
    // type so callers (e.g. handlers) receive IAssetRepository, not FakeAssetRepository.
    IAssetRepository IUnitOfWork.Assets => Assets;
    IAssetAssignmentRepository IUnitOfWork.AssetAssignments => AssetAssignments;
    IEmployeeRepository IUnitOfWork.Employees => Employees;
    IVendorRepository IUnitOfWork.Vendors => Vendors;
    ICategoryRepository IUnitOfWork.Categories => Categories;
    IDepartmentRepository IUnitOfWork.Departments => Departments;
    IMaintenanceRecordRepository IUnitOfWork.MaintenanceRecords => MaintenanceRecords;
    IAssetIssueRepository IUnitOfWork.AssetIssues => AssetIssues;

    /// <summary>Number of times <see cref="SaveChangesAsync"/> has been called.</summary>
    public int SaveChangesCallCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }

    public void Dispose()
    {
        // Nothing to dispose for an in-memory store.
    }

    /// <summary>Reset all in-memory stores and the save counter. Useful between phases of a single test.</summary>
    public void Reset()
    {
        Assets.Clear();
        AssetAssignments.Clear();
        Employees.Clear();
        Vendors.Clear();
        Categories.Clear();
        Departments.Clear();
        MaintenanceRecords.Clear();
        AssetIssues.Clear();
        SaveChangesCallCount = 0;
    }
}
