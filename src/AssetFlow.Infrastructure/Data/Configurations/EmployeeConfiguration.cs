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

        // P2.2: org structure. Two optional FKs:
        //  - DepartmentId → Department (the employee's home department)
        //  - ManagerId    → Employee   (self-referencing, direct manager)
        // Both Restrict on the relational fallback (SQLite). Cosmos has
        // no referential integrity — the property still exists on the
        // document, but no cascade or restrict is enforced at the
        // storage layer. The self-reference in particular is the
        // tricky one — the Cosmos provider has historically been
        // picky about self-refs, but the per-property explicit FK
        // declaration here is the supported shape.
        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(e => e.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique-on-Email: enforced at the seed path (P0.0.6) rather than a
        // Cosmos-side constraint (see CategoryConfiguration for rationale).
    }
}