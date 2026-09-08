using System.Text.Json;
using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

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
    private readonly IUserContext? _userContext;

    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<AssetIssue> AssetIssues => Set<AssetIssue>();

    /// <summary>P3 close-out: append-only audit trail (see <see cref="AuditLog"/>).</summary>
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    /// <summary>
    /// Default constructor used by the design-time tools and tests
    /// that don't care about the current user (audit rows in that
    /// path will record <c>UserId = null</c>).
    /// </summary>
    public AssetFlowDbContext(DbContextOptions<AssetFlowDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Runtime constructor used by the DI container. The
    /// <see cref="IUserContext"/> is optional — when present the audit
    /// row's <c>UserId</c> is stamped with the current operator.
    /// </summary>
    public AssetFlowDbContext(
        DbContextOptions<AssetFlowDbContext> options,
        IUserContext? userContext) : base(options)
    {
        _userContext = userContext;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AssetFlowDbContext).Assembly);
    }

    /// <summary>
    /// P3 close-out: scans the change tracker for added / modified /
    /// removed domain entities and emits a corresponding
    /// <see cref="AuditLog"/> row for each before delegating to the
    /// base implementation. The audit rows are added to the same
    /// context so EF Core writes them in the same transaction.
    ///
    /// Notes:
    ///   - Only tracked changes on the 8 auditable entity types emit
    ///     rows. <c>AuditLog</c> itself is excluded (we don't audit
    ///     the audit trail — recursion guard).
    ///   - The current <see cref="IUserContext.UserId"/> (if any) is
    ///     stamped; null for background jobs / seeds.
    ///   - JSON blobs are truncated to <see cref="MaxJsonLength"/>
    ///     bytes to keep individual documents well under the 2 MB
    ///     Cosmos cap.
    /// </summary>
    public const int MaxJsonLength = 8 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public override int SaveChanges()
    {
        ApplyAudit();
        return base.SaveChanges();
    }

    // Sync overload with explicit acceptAllChangesOnSuccess. EF Core
    // routes the parameterless SaveChanges() through this overload
    // internally — re-running ApplyAudit here would double-write audit
    // rows. Skip the audit pass and let the parameterless one own it.

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
        => base.SaveChanges(acceptAllChangesOnSuccess);

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAudit();
        return base.SaveChangesAsync(cancellationToken);
    }

    // Same routing concern as the sync overload. The parameterless
    // SaveChangesAsync(CancellationToken) owns the audit pass; this
    // overload just delegates to base.

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
        => base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

    private void ApplyAudit()
    {
        // Filter for entries that are in an auditable state and on a
        // tracked entity type we want to log. AuditLog itself is
        // excluded — the typeof check below would catch it but the
        // explicit skip makes the intent obvious.
        var entries = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && e.Entity is not AuditLog)
            .ToList();

        if (entries.Count == 0) return;

        var userId = _userContext?.IsAuthenticated == true ? _userContext.UserId : null;

        foreach (var entry in entries)
        {
            var entityName = entry.Entity.GetType().Name;
            var entityId = ResolveEntityId(entry);

            AuditLog row = entry.State switch
            {
                EntityState.Added => AuditLog.ForAddedOrRemoved(
                    entityName, entityId, AuditAction.Added, userId,
                    SnapshotFor(entry, useCurrent: true)),

                EntityState.Deleted => AuditLog.ForAddedOrRemoved(
                    entityName, entityId, AuditAction.Removed, userId,
                    SnapshotFor(entry, useCurrent: false)),

                EntityState.Modified => BuildModifiedRow(entry, entityName, entityId, userId),

                _ => throw new InvalidOperationException($"Unreachable: {entry.State}"),
            };

            AuditLogs.Add(row);
        }
    }

    private static string ResolveEntityId(EntityEntry entry)
    {
        // Most entities have a Guid Id. We serialise it as a string so
        // the partition key + EntityId index stay string-typed. The
        // shadow property lookup is the EF Core-idiomatic way to read
        // the PK without a hard dependency on every entity type.
        var idProp = entry.Properties
            .FirstOrDefault(p => p.Metadata.IsPrimaryKey());

        if (idProp?.CurrentValue is null && idProp?.OriginalValue is null)
            return string.Empty;

        return (idProp?.CurrentValue ?? idProp?.OriginalValue)?.ToString() ?? string.Empty;
    }

    private static AuditLog BuildModifiedRow(
        EntityEntry entry, string entityName, string entityId, string? userId)
    {
        var diff = new Dictionary<string, object?>();
        foreach (var prop in entry.Properties)
        {
            if (prop.IsModified)
            {
                diff[prop.Metadata.Name] = new
                {
                    from = prop.OriginalValue,
                    to = prop.CurrentValue,
                };
            }
        }

        var json = JsonSerializer.Serialize(diff, JsonOptions);
        var truncated = Truncate(json, MaxJsonLength);
        return AuditLog.ForModified(entityName, entityId, userId, truncated);
    }

    private static string SnapshotFor(EntityEntry entry, bool useCurrent)
    {
        var snapshot = new Dictionary<string, object?>();
        foreach (var prop in entry.Properties)
        {
            var value = useCurrent ? prop.CurrentValue : prop.OriginalValue;
            snapshot[prop.Metadata.Name] = value;
        }

        var json = JsonSerializer.Serialize(snapshot, JsonOptions);
        return Truncate(json, MaxJsonLength);
    }

    private static string Truncate(string value, int maxBytes)
    {
        // Cheap character-based truncation — fine for an audit
        // soft-cap. Worst case it lands slightly over the byte limit
        // (multi-byte UTF-8) but well clear of the Cosmos 2 MB ceiling.
        return value.Length <= maxBytes ? value : value[..maxBytes];
    }
}