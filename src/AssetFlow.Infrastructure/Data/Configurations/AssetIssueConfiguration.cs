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

        builder.Property(i => i.ReportedBy).HasMaxLength(128).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(2000).IsRequired();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(i => i.ResolutionNotes).HasMaxLength(2000);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(i => i.AssetId);
    }
}