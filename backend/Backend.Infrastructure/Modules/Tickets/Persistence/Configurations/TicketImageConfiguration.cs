using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence.Configurations;

internal sealed class TicketImageConfiguration : IEntityTypeConfiguration<TicketImage>
{
    public void Configure(EntityTypeBuilder<TicketImage> builder)
    {
        builder.ToTable("TicketImages");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.ImageUrl).HasMaxLength(500).IsRequired();
        builder.Property(i => i.ImageType).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Caption).HasMaxLength(255);
        builder.Property(i => i.UploadedAt).HasDefaultValueSql("now()");
    }
}
