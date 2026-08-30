using AssetFlow.Domain.Entities;
using AssetFlow.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        // Cosmos: container name + explicit partition key. /id keeps the partition
        // equal to the aggregate's primary key, which is the dominant read pattern
        // (asset detail pages load by id).
        builder.ToContainer("Assets");
        builder.HasPartitionKey(a => a.Id);
        builder.HasKey(a => a.Id);

        // AssetTag is a value object — embedded as a sub-document on the Asset.
        // No HasIndex(...) inside OwnsOne: Cosmos uses container-level indexing
        // policies, not per-property indexes. The default policy already indexes
        // every scalar, including the Tag value, which is what we want.
        builder.OwnsOne(a => a.Tag, tag =>
        {
            tag.Property(t => t.Value)
                .HasMaxLength(20)
                .IsRequired();
        });

        builder.Property(a => a.Name)
            .HasMaxLength(200)
            .IsRequired();

        // Enum stored as string. Cosmos serializes enums naturally; the explicit
        // conversion is kept for clarity and to insulate against EF Core defaults.
        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // AssignedToEmployeeId is null when the asset is not checked out. The Cosmos
        // partition key is /id (the asset's own Id), so cross-employee queries ("what
        // does Alice have?") still fan out — but the dashboard's per-asset reads stay
        // single-partition. Nullable Guid is supported natively on the Cosmos provider.
        builder.Property(a => a.AssignedToEmployeeId);

        builder.Property(a => a.SerialNumber).HasMaxLength(100);
        builder.Property(a => a.Model).HasMaxLength(100);
        builder.Property(a => a.Description).HasMaxLength(2000);
        builder.Property(a => a.Notes).HasMaxLength(2000);

        // P2.2: WarrantyExpiry is DateOnly (renamed from WarrantyExpiresAt
        // : DateTimeOffset). The Cosmos provider stores DateOnly as
        // DateTime under the hood, so the explicit conversion round-trips
        // to midnight UTC and back — matches what the Cosmos Data
        // Explorer shows when you inspect an asset document.
        builder.Property(a => a.WarrantyExpiry)
            .HasConversion<DateTime?>(
                d => d.HasValue ? d.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
                v => v.HasValue ? DateOnly.FromDateTime(v.Value) : (DateOnly?)null);

        // Cosmos has no referential integrity — OnDelete is a no-op on the provider.
        // The FK properties still exist on the document, so reads work; we just
        // stop declaring delete behaviour that the provider can't enforce.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(a => a.CategoryId);

        builder.HasOne<Vendor>()
            .WithMany()
            .HasForeignKey(a => a.VendorId);
    }
}