using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Appointments.Entities;
using RepairShop.Domain.Modules.Appointments.Enums;

namespace RepairShop.Infrastructure.Modules.Appointments.Persistence.Configurations;

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(a => a.Id);
        builder.Property<uint>("xmin").IsRowVersion();

        builder.Property(a => a.FullName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Phone).HasMaxLength(20).IsRequired();
        builder.Property(a => a.DeviceType).HasMaxLength(20);
        builder.Property(a => a.Brand).HasMaxLength(50);
        builder.Property(a => a.Model).HasMaxLength(100);
        builder.Property(a => a.SerialNumber).HasMaxLength(100);
        builder.Property(a => a.IssueDescription).HasMaxLength(500);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(AppointmentStatus.Pending);
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(30).HasDefaultValue(AppointmentType.Repair);
        builder.Property(a => a.RejectionReason).HasMaxLength(500);
        builder.Property(a => a.ConfirmedByUserId).IsRequired(false);
        builder.Property(a => a.HandledByUserId).IsRequired(false);
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(a => a.LookupTokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(a => a.LookupTokenHash).IsUnique();

        builder.HasOne<TimeSlotConfig>().WithMany().HasForeignKey(a => a.TimeSlotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.AppointmentDate, a.TimeSlotId });
        builder.HasIndex(a => a.Phone);
        builder.HasIndex(a => a.HandledByUserId);
        builder.HasIndex(a => a.ParentTicketId);
        // Cross-module FKs (Appointment->Customer, User, RepairTicket) đã chuyển sang CrossModuleForeignKeyConfiguration.
    }
}
