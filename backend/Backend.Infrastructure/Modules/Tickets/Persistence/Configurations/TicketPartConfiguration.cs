using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence.Configurations;

internal sealed class TicketPartConfiguration : IEntityTypeConfiguration<TicketPart>
{
    public void Configure(EntityTypeBuilder<TicketPart> builder)
    {
        builder.ToTable("TicketParts");
        builder.HasKey(tp => tp.Id);
        builder.Property(tp => tp.UnitPriceAtUse).HasColumnType("decimal(12,2)");
        builder.Property(tp => tp.CostPriceAtUse).HasColumnType("decimal(12,2)");
    }
}
