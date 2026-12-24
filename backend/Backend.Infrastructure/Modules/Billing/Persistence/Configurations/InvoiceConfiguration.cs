using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Billing.Entities;
using RepairShop.Domain.Modules.Billing.Enums;

namespace RepairShop.Infrastructure.Modules.Billing.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.TotalAmount).HasColumnType("decimal(12,2)");
        builder.Property(i => i.PaymentMethod).HasConversion<string>().HasMaxLength(20).HasDefaultValue(PaymentMethod.Cash);
        builder.Property(i => i.CreatedAt).HasDefaultValueSql("now()");
        // Cross-module FKs (Invoice->RepairTicket, Invoice->User, Invoice->Quote) đã chuyển sang CrossModuleForeignKeyConfiguration.
    }
}
