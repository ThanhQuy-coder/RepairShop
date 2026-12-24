using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Quotes.Enums;

namespace RepairShop.Infrastructure.Modules.Quotes.Persistence.Configurations;

internal sealed class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.ToTable("Quotes");

        builder.HasKey(q => q.Id);

        builder.Property(q => q.Description).IsRequired();
        builder.Property(q => q.TotalAmount).HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(q => q.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(QuoteStatus.Pending);
        builder.Property(q => q.RejectReason).HasMaxLength(255);
        builder.Property(q => q.Version).IsRequired();
        builder.HasIndex(q => new { q.RepairTicketId, q.Version }).IsUnique();
        builder.HasOne<Quote>()
            .WithMany()
            .HasForeignKey(q => q.PreviousQuoteId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(q => q.CreatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(q => q.RepairTicketId);

        builder.HasMany(q => q.Items)
            .WithOne()
            .HasForeignKey(i => i.QuoteId)
            .OnDelete(DeleteBehavior.Cascade);
        // Cross-module FKs (Quote->RepairTicket, Quote->User) đã chuyển sang CrossModuleForeignKeyConfiguration.
    }
}
