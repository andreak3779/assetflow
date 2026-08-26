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

        builder.Property(r => r.Description).HasMaxLength(2000).IsRequired();
        builder.Property(r => r.PerformedBy).HasMaxLength(128).IsRequired();

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(r => r.ResolutionNotes).HasMaxLength(2000);
        builder.Property(r => r.CancellationReason).HasMaxLength(1000);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(r => r.AssetId);
    }
}