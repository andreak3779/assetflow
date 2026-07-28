using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class AssetIssueConfiguration : IEntityTypeConfiguration<AssetIssue>
{
    public void Configure(EntityTypeBuilder<AssetIssue> builder)
    {
        builder.ToTable("AssetIssues");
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
            .HasForeignKey(i => i.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.AssetId, i.Status })
            .HasDatabaseName("IX_AssetIssues_AssetId_Status");
    }
}