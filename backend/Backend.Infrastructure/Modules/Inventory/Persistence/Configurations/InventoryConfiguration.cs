using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Inventory.Entities;

namespace RepairShop.Infrastructure.Persistence.Configurations;

public class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("Inventories");
        builder.HasKey(i => i.Id);
        builder.HasIndex(i => i.PartId).IsUnique();
        builder.HasOne<Part>().WithOne().HasForeignKey<Inventory>(i => i.PartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(i => i.Transactions)
            .WithOne()
            .HasForeignKey(t => t.PartId)
            .HasPrincipalKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
