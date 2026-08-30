using AssetFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetFlow.Infrastructure.Data.Configurations;

public class AssetAssignmentConfiguration : IEntityTypeConfiguration<AssetAssignment>
{
    public void Configure(EntityTypeBuilder<AssetAssignment> builder)
    {
        // Cosmos: container name + explicit partition key. We partition by /assetId
        // because every read of an AssetAssignment happens in the context of its
        // asset (detail page, history list, "active assignment" lookup). Point
        // reads by Id still work, but they need a cross-partition query — acceptable
        // because the assignment history page almost always starts from an asset.
        builder.ToContainer("AssetAssignments");
        builder.HasPartitionKey(a => a.AssetId);
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AssignedByUserId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(a => a.ReturnedByUserId)
            .HasMaxLength(128);

        // P2.2: free-form notes captured at assignment time. Append-only;
        // the entity only exposes a setter through the constructor. Max
        // length matches the descriptive field cap used elsewhere (Notes
        // on Asset) — anything longer is a candidate for its own entity.
        builder.Property(a => a.Notes).HasMaxLength(2000);

        // Cosmos has no referential integrity. FK properties stay on the document.
        builder.HasOne<Asset>()
            .WithMany()
            .HasForeignKey(a => a.AssetId);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(a => a.EmployeeId);
    }
}