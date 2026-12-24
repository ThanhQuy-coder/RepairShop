using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Billing.Entities;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Domain.Modules.Quotes;
using RepairShop.Domain.Modules.Reviews.Entities;
using RepairShop.Domain.Modules.SLA.Entities;
using RepairShop.Domain.Modules.Tickets;

namespace RepairShop.Infrastructure.Persistence;

/// <summary>
/// Khai báo các ràng buộc khóa ngoại (Foreign Keys) xuyên module ở mức vật lý PostgreSQL
/// mà không cần C# navigation property hai chiều trong Backend.Domain (bảo toàn 100% schema hiện hữu).
/// </summary>
internal static class CrossModuleForeignKeyConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        // Customers -> Identity (SetNull khi xóa User)
        modelBuilder.Entity<Customer>()
            .HasOne<User>()
            .WithOne()
            .HasForeignKey<Customer>(c => c.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Devices -> Customers (giữ nguyên Cascade hiện hữu trên DB)
        modelBuilder.Entity<Device>()
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(d => d.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tickets -> Customers & Devices (tạm giữ navigation phía RepairTicket cho tới MIG-09)
        modelBuilder.Entity<RepairTicket>()
            .HasOne(t => t.Customer)
            .WithMany()
            .HasForeignKey(t => t.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RepairTicket>()
            .HasOne(t => t.Device)
            .WithMany()
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        // SLA -> Tickets (giữ nguyên Cascade hiện hữu trên DB, bỏ C# navigation khỏi TicketSLA)
        modelBuilder.Entity<TicketSLA>()
            .HasOne<RepairTicket>()
            .WithMany()
            .HasForeignKey(x => x.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        // Billing (Invoice) -> Tickets (1:1 Cascade), Identity (Restrict), Quotes (Restrict)
        modelBuilder.Entity<Invoice>()
            .HasOne<RepairTicket>()
            .WithOne()
            .HasForeignKey<Invoice>(i => i.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Invoice>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(i => i.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Invoice>()
            .HasOne<Quote>()
            .WithMany()
            .HasForeignKey(i => i.QuoteId)
            .OnDelete(DeleteBehavior.Restrict);

        // Reviews (Review) -> Tickets (1:1 Cascade)
        modelBuilder.Entity<Review>()
            .HasOne<RepairTicket>()
            .WithOne()
            .HasForeignKey<Review>(r => r.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
