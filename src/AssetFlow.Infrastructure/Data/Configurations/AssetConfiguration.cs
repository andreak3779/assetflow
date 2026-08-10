using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("Assets");
        builder.HasKey(a => a.Id);

        // AssetTag is a value object — map to a single column on the same table.
        builder.OwnsOne(a => a.Tag, tag =>
        {
            tag.Property(t => t.Value)
                .HasColumnName("Tag")
                .HasMaxLength(20)
                .IsRequired();

            // Unique index on the value-object column — declared inside OwnsOne.
            tag.HasIndex(t => t.Value)
                .IsUnique()
                .HasDatabaseName("IX_Assets_Tag");
        });

        builder.Property(a => a.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(a => a.SerialNumber).HasMaxLength(100);
        builder.Property(a => a.Model).HasMaxLength(100);
        builder.Property(a => a.Notes).HasMaxLength(2000);

        // FKs — restrict to prevent cascading deletes through the asset graph.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(a => a.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Vendor>()
            .WithMany()
            .HasForeignKey(a => a.VendorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}