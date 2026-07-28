using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// EF Core DbContext for the AssetFlow platform. Combines the
/// 8 domain entity sets with ASP.NET Core Identity tables.
/// </summary>
public class AssetFlowDbContext : IdentityDbContext<ApplicationUser>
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