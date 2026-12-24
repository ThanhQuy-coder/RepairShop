using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.SLA.Entities;

namespace RepairShop.Infrastructure.Modules.SLA.Persistence.Configurations;

internal sealed class TicketSLAConfiguration : IEntityTypeConfiguration<TicketSLA>
{
    public void Configure(EntityTypeBuilder<TicketSLA> builder)
    {
        builder.ToTable("TicketSLAs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StatusCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.RepairTicketId, x.Status });
        // Cross-module FK TicketSLA -> RepairTicket đã chuyển sang CrossModuleForeignKeyConfiguration.
        builder.HasOne(x => x.SLAPolicy).WithMany()
            .HasForeignKey(x => x.SLAPolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}
