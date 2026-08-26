using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        // Lookup table — /id partition key.
        builder.ToContainer("Employees");
        // Bug #9: renamed EmployeeID → Id. The C# property is the Cosmos JSON
        // property name verbatim on the document provider, so documents now
        // carry "id" instead of "EmployeeID". For a portfolio app that's a
        // net win; for a real migration we'd add a JsonPropertyName mapping
        // so existing documents still deserialize.
        builder.HasPartitionKey(e => e.Id);
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever(); // Guid is assigned in the domain factory.

        // EmployeeNumber is a value object — embedded as a sub-document.
        builder.OwnsOne(e => e.EmployeeNumber, en =>
        {
            en.Property(x => x.Value)
                .HasMaxLength(20)
                .IsRequired();
        });

        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(256).IsRequired();

        // Unique-on-Email: enforced at the seed path (P0.0.6) rather than a
        // Cosmos-side constraint (see CategoryConfiguration for rationale).
    }
}