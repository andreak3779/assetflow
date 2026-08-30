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

        // P2.2: optional manager FK. Cosmos has no referential integrity
        // — the property still exists on the document, but no cascade or
        // restrict is enforced at the storage layer. Restrict is declared
        // for the relational fallback (SQLite in tests) where it does
        // mean something.
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(d => d.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique-on-Code: same comment as CategoryConfiguration — enforced at the
        // seed path (P0.0.6) rather than via a Cosmos-side constraint.
    }
}