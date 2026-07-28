using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        // The C# property is named EmployeeID; map it to a clean 'Id' column.
        builder.Property(e => e.EmployeeID)
            .HasColumnName("Id")
            .ValueGeneratedNever(); // Guid is assigned in the domain factory.

        builder.HasKey(e => e.EmployeeID);

        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(256).IsRequired();

        builder.HasIndex(e => e.Email).IsUnique().HasDatabaseName("IX_Employees_Email");
    }
}