using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
    {
        // Partitioned by /assetId: maintenance records are read alongside the asset.
        builder.ToContainer("MaintenanceRecords");
        builder.HasPartitionKey(r => r.AssetId);
        builder.HasKey(r => r.Id);

        // P2.4: Title required, ≤ 200 chars (matches the validator + entity guard).
        builder.Property(r => r.Title).HasMaxLength(200).IsRequired();

        builder.Property(r => r.Description).HasMaxLength(2000).IsRequired();

        // P2.4: LoggedByUserId is the audit-trail FK to ApplicationUser.
        // Treated as a plain string column (matches the Identity
        // AspNetUsers.Id column on the SQLite Identity context). No
        // navigation property — we don't want a cross-context FK.
        builder.Property(r => r.LoggedByUserId).HasMaxLength(128).IsRequired();

        // P2.4: enum stored as string. The HasConversion<string>() is
        // kept for clarity and to insulate against EF Core defaults —
        // it also gives us stable storage across renumberings of the
        // enum values (e.g. MaintenanceStatus shifted members when
        // InProgress was inserted).
        builder.Property(r => r.Type)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // P2.4: DateOnly mapping. The Cosmos provider stores DateOnly as
        // DateTime under the hood (it has no native DateOnly
        // representation), so the explicit conversion round-trips to
        // midnight UTC and back. Same pattern as B1's
        // Asset.WarrantyExpiry mapping.
        builder.Property(r => r.ScheduledDate)
            .HasConversion<DateTime>(
                d => d.ToDateTime(TimeOnly.MinValue),
                v => DateOnly.FromDateTime(v))
            .IsRequired();

        builder.Property(r => r.CompletedDate)
            .HasConversion<DateTime?>(
                d => d.HasValue ? d.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
                v => v.HasValue ? DateOnly.FromDateTime(v.Value) : (DateOnly?)null);

        builder.Property(r => r.Notes).HasMaxLength(2000);
        builder.Property(r => r.ResolutionNotes).HasMaxLength(2000);
        builder.Property(r => r.CancellationReason).HasMaxLength(1000);

        // P2.4: Vendor FK. Cosmos has no referential integrity, so
        // OnDelete is a no-op on the provider; the SQLite fallback
        // keeps the FK semantics so the integration tests catch
        // dangling vendor references.
        builder.HasOne<Vendor>()
            .WithMany()
            .HasForeignKey(r => r.VendorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(r => r.AssetId);
    }
}