using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// EF Core DbContext for the AssetFlow domain entities. Cosmos-backed
/// in dev/test/prod. Identity tables live on
/// <c>AssetFlowIdentityDbContext</c> instead — see P1.1 in the status
/// doc for the split rationale (Cosmos provider doesn't support
/// Identity's <c>ConcurrencyStamp</c> as a concurrency token).
/// </summary>
public class AssetFlowDbContext : DbContext
{
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<AssetIssue> AssetIssues => Set<AssetIssue>();

    public AssetFlowDbContext(DbContextOptions<AssetFlowDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AssetFlowDbContext).Assembly);
    }
}