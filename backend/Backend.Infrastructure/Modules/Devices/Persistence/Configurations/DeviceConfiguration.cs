using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Devices.Entities;

namespace RepairShop.Infrastructure.Modules.Devices.Persistence.Configurations;

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices");

        builder.HasKey(d => d.Id); // PK

        builder.Property(d => d.DeviceType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.Brand).HasMaxLength(50).IsRequired();
        builder.Property(d => d.Model).HasMaxLength(100).IsRequired();
        builder.Property(d => d.SerialNumber).HasMaxLength(100);
        builder.Property(d => d.CreatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(d => d.SerialNumber).IsUnique();
        builder.HasIndex(d => d.CustomerId);
        builder.HasIndex(d => d.DeviceModelId);

        builder.HasOne(d => d.DeviceModel)
            .WithMany(m => m.Devices)
            .HasForeignKey(d => d.DeviceModelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cross-module FKs (Device->Customer, RepairTicket->Device) đã chuyển sang CrossModuleForeignKeyConfiguration.
    }
}
