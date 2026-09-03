using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class AssetIssueConfiguration : IEntityTypeConfiguration<AssetIssue>
{
    public void Configure(EntityTypeBuilder<AssetIssue> builder)
    {
        // Partitioned by /assetId: every read of an issue is in the context of an asset
        // (asset detail page). The dashboard's "all open issues" query (P0.0.7) will
        // fan out across partitions, but that's the only such query.
        builder.ToContainer("AssetIssues");
        builder.HasPartitionKey(i => i.AssetId);
        builder.HasKey(i => i.Id);

        // P2.3: Title is required (the entity throws ArgumentException on
        // null/whitespace, but the validator runs first at the wire boundary).
        builder.Property(i => i.Title).HasMaxLength(200).IsRequired();

        builder.Property(i => i.Description).HasMaxLength(2000).IsRequired();

        // Enum stored as string (matches AssetStatus / MaintenanceStatus
        // conventions). Cosmos serializes enums naturally; the explicit
        // conversion is kept for clarity and to insulate against EF Core
        // defaults.
        builder.Property(i => i.Priority)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // P2.3 audit trail. Max length matches the ApplicationUser.Id
        // column on the Identity side (string).
        builder.Property(i => i.ResolvedByUserId).HasMaxLength(128);

        builder.Property(i => i.ResolutionNotes).HasMaxLength(2000);

        // ReportedByEmployeeId is the FK to the employee who filed the
        // issue. Cosmos has no referential integrity — the property still
        // exists on the document so reads work; we just don't declare
        // delete behaviour the provider can't enforce. OnDelete(Restrict)
        // is harmless on the SQLite fallback (no cascades).
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(i => i.ReportedByEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(i => i.AssetId);
    }
}