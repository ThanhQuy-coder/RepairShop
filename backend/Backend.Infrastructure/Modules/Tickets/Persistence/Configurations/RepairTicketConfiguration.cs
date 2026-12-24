using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence.Configurations;

internal sealed class RepairTicketConfiguration : IEntityTypeConfiguration<RepairTicket>
{
    public void Configure(EntityTypeBuilder<RepairTicket> builder)
    {
        builder.ToTable("RepairTickets");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.TicketCode).HasMaxLength(20).IsRequired();
        builder.HasIndex(t => t.TicketCode).IsUnique();

        builder.Property(t => t.IssueReported).IsRequired();
        builder.Property(t => t.DiagnosisResult);
        builder.Property(t => t.DiagnosticDeposit).HasColumnType("decimal(12,2)").HasDefaultValue(0);
        builder.Property(t => t.CreatedAt).HasDefaultValueSql("now()");

        builder.Property(t => t.ConditionNotes).HasMaxLength(1000);
        builder.Property(t => t.RiskWarning).HasMaxLength(500);

        builder.Property(t => t.RootCause).HasMaxLength(500);
        builder.Property(t => t.RecommendedRepair).HasMaxLength(1000);
        builder.Property(t => t.RequiredPartsNote).HasMaxLength(500);

        builder.HasOne(t => t.Status)
            .WithMany()
            .HasForeignKey(t => t.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ParentTicket)
            .WithMany(t => t.WarrantyTickets)
            .HasForeignKey(t => t.ParentTicketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.StatusId);
        builder.HasIndex(t => t.TechnicianId);
        builder.HasIndex(t => t.CustomerId);
        builder.HasIndex(t => t.ParentTicketId);

        builder.HasMany(t => t.StatusHistories)
            .WithOne()
            .HasForeignKey(h => h.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(t => t.Images)
            .WithOne()
            .HasForeignKey(i => i.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(t => t.TicketParts)
            .WithOne()
            .HasForeignKey(p => p.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
