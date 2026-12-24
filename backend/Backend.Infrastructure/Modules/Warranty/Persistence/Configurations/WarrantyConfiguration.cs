using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Warranty.Enums;

namespace RepairShop.Infrastructure.Modules.Warranty.Persistence.Configurations;

internal sealed class WarrantyConfiguration : IEntityTypeConfiguration<Domain.Modules.Warranty.Entities.Warranty>
{
    public void Configure(EntityTypeBuilder<Domain.Modules.Warranty.Entities.Warranty> builder)
    {
        builder.ToTable("Warranties");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.StartDate).HasColumnType("date").IsRequired();
        builder.Property(w => w.EndDate).HasColumnType("date").IsRequired();
        builder.Property(w => w.Terms).HasMaxLength(500);
        builder.Property(w => w.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(w => w.WarrantyCode).HasMaxLength(20).IsRequired();
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(WarrantyStatus.Active);
        builder.HasOne(w => w.WarrantyPackage)
            .WithMany()
            .HasForeignKey(w => w.WarrantyPackageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(w => w.WarrantyPackageId);
        builder.HasIndex(w => w.RepairTicketId).IsUnique();
        builder.HasIndex(w => w.WarrantyCode).IsUnique();
        // Cross-module FK Warranty -> RepairTicket đã chuyển sang CrossModuleForeignKeyConfiguration.
    }
}
