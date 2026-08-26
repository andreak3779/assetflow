using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        // Lookup table — /id partition key.
        builder.ToContainer("Departments");
        builder.HasPartitionKey(d => d.Id);
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Name).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Code).HasMaxLength(20).IsRequired();

        // Unique-on-Code: same comment as CategoryConfiguration — enforced at the
        // seed path (P0.0.6) rather than via a Cosmos-side constraint.
    }
}