using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Reviews.Entities;

namespace RepairShop.Infrastructure.Modules.Reviews.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Comment).HasMaxLength(500);
        builder.Property(r => r.IsVisible).HasDefaultValue(true);
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(r => r.RepairTicketId).IsUnique(); // BR-11: tối đa 1 Review/ticket
        builder.ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "\"Rating\" >= 1 AND \"Rating\" <= 5"));
        // Cross-module FK Review -> RepairTicket đã chuyển sang CrossModuleForeignKeyConfiguration.
    }
}
