using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        // Lookup table — /id partition key, single property read pattern.
        builder.ToContainer("Categories");
        builder.HasPartitionKey(c => c.Id);
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(500);

        // Unique-on-Name was enforced via HasIndex in the relational provider.
        // On Cosmos it would need a stored procedure or container-side constraint;
        // the SeedData path (P0.0.6) keeps names unique by construction. We
        // surface the requirement via a comment, not an enforced index.
    }
}