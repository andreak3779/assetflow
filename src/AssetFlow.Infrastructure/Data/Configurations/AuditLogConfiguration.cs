using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core mapping for <see cref="AuditLog"/>. P3 close-out.
///
/// Partitioning: <see cref="AuditLog.EntityName"/> is the Cosmos
/// partition key. This keeps the "audit for entity X" query single-
/// partition (composite index on <c>EntityName</c> + <c>EntityId</c>)
/// while spreading write load across partitions when different entity
/// types change in the same transaction.
///
/// Constraints:
///   - <c>EntityName</c> and <c>EntityId</c> are required (an audit row
///     without these is useless).
///   - <c>Action</c> stored as a string (max 16 chars) — matches the
///     other enums in the project and is forward-compatible.
///   - <c>Changes</c> / <c>Snapshot</c> allow up to 8 KB — Cosmos has a
///     2 MB document limit per row, and an 8 KB cap on the JSON blobs
///     leaves headroom for the rest of the row.
///   - No FKs: audit rows must outlive the entities they describe.
/// </summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToContainer("AuditLogs");
        builder.HasPartitionKey(a => a.EntityName);
        builder.HasKey(a => a.Id);

        builder.Property(a => a.EntityName)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.EntityId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.Action)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(a => a.UserId)
            .HasMaxLength(128);

        builder.Property(a => a.Timestamp)
            .IsRequired();

        // Diff blob for Modified rows. Nullable — only set when the
        // action is Modified. The cap is a soft guardrail against
        // pathological diffs (many column updates); the change-tracker
        // will truncate further if needed.
        builder.Property(a => a.Changes)
            .HasMaxLength(8 * 1024);

        // Full snapshot for Added / Removed rows. Nullable — only set
        // on Added / Removed.
        builder.Property(a => a.Snapshot)
            .HasMaxLength(8 * 1024);

        // Composite index for the "audit for entity X" query (within a
        // partition). Cosmos uses the partition key + this index.
        builder.HasIndex(a => new { a.EntityName, a.EntityId });
    }
}
