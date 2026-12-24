using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence.Configurations;

internal sealed class RepairTicketStatusHistoryConfiguration : IEntityTypeConfiguration<RepairTicketStatusHistory>
{
    public void Configure(EntityTypeBuilder<RepairTicketStatusHistory> builder)
    {
        builder.ToTable("RepairTicketStatusHistories");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Note).HasMaxLength(255);
        builder.Property(h => h.ChangedAt).HasDefaultValueSql("now()");

        builder.HasOne(h => h.Status).WithMany().HasForeignKey(h => h.StatusId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(h => h.RepairTicketId);
    }
}
