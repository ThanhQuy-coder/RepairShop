using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Customers.Entities;

namespace RepairShop.Infrastructure.Modules.Customers.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(c => c.Id); // PK

        builder.Property(c => c.FullName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Phone).HasMaxLength(20).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(150);
        builder.Property(c => c.Address).HasMaxLength(255);
        builder.Property(c => c.CreatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(c => c.Phone).IsUnique();               // Unique
        builder.HasIndex(c => c.Email).IsUnique();                // Unique, nullable OK
        builder.HasIndex(c => c.UserId).IsUnique().HasFilter(null); // Unique 1 User <-> 1 Customer, filter cho phép nhiều NULL

        // Cross-module FKs (Customer->User, Device->Customer, RepairTicket->Customer)
        // đã được chuyển sang CrossModuleForeignKeyConfiguration để bỏ navigation hai chiều.
    }
}
