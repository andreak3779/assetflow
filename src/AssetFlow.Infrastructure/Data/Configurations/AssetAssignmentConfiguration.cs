using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class AssetAssignmentConfiguration : IEntityTypeConfiguration<AssetAssignment>
{
    public void Configure(EntityTypeBuilder<AssetAssignment> builder)
    {
        builder.ToTable("AssetAssignments");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AssignedByUserId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(a => a.ReturnedByUserId)
            .HasMaxLength(128);

        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(a => a.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Compound index — fast "active assignments for an asset" lookups.
        builder.HasIndex(a => new { a.AssetId, a.ReturnedAt })
            .HasDatabaseName("IX_AssetAssignments_AssetId_ReturnedAt");

        builder.HasIndex(a => new { a.EmployeeId, a.ReturnedAt })
            .HasDatabaseName("IX_AssetAssignments_EmployeeId_ReturnedAt");
    }
}