using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> builder)
    {
        // Lookup table — /id partition key.
        builder.ToContainer("Vendors");
        builder.HasPartitionKey(v => v.Id);
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Name).HasMaxLength(200).IsRequired();
        builder.Property(v => v.ContactEmail).HasMaxLength(256).IsRequired();
        builder.Property(v => v.Phone).HasMaxLength(50);
    }
}