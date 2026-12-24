using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Inventory.Entities;
using RepairShop.Domain.Modules.Tickets;

namespace RepairShop.Infrastructure.Persistence.Configurations;

public class TicketPartConfiguration : IEntityTypeConfiguration<TicketPart>
{
    public void Configure(EntityTypeBuilder<TicketPart> builder)
    {
        builder.ToTable("TicketParts");
        builder.HasKey(tp => tp.Id);
        builder.Property(tp => tp.UnitPriceAtUse).HasColumnType("decimal(12,2)"); // snapshot giá — Data Dictionary Tuần 2
        builder.Property(tp => tp.CostPriceAtUse).HasColumnType("decimal(12,2)");

        builder.HasOne(tp => tp.Part).WithMany().HasForeignKey(tp => tp.PartId).OnDelete(DeleteBehavior.Restrict);
    }
}
