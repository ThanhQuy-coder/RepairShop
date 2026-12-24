using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Domain.Modules.Identity.Entities;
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
    }
}
