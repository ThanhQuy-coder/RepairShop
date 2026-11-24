using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Quotes;

namespace RepairShop.Infrastructure.Persistence.Configurations;

public class QuoteItemConfiguration : IEntityTypeConfiguration<QuoteItem>
{
    public void Configure(EntityTypeBuilder<QuoteItem> builder)
    {
        builder.ToTable("QuoteItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.ItemType).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Description).HasMaxLength(255).IsRequired();
        builder.Property(i => i.UnitPrice).HasColumnType("decimal(12,2)");

        builder.HasOne(i => i.Part)
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Restrict); // không xoá Part nếu còn nằm trong báo giá cũ

        builder.HasOne(i => i.Service)
            .WithMany()
            .HasForeignKey(i => i.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
