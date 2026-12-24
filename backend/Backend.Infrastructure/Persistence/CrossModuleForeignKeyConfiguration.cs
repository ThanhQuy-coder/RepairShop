using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Appointments.Entities;
using RepairShop.Domain.Modules.Billing.Entities;
using RepairShop.Domain.Modules.Catalog.Entities;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Domain.Modules.Inventory.Entities;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Reviews.Entities;
using RepairShop.Domain.Modules.SLA.Entities;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Domain.Modules.Warranty.Entities;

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

        // Tickets -> Customers, Devices, Identity (Receptionist/Technician)
        modelBuilder.Entity<RepairTicket>()
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(t => t.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RepairTicket>()
            .HasOne<Device>()
            .WithMany()
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RepairTicket>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.ReceptionistId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RepairTicket>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ticket child entities -> Identity / Inventory
        modelBuilder.Entity<RepairTicketStatusHistory>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(h => h.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TicketImage>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(i => i.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TicketPart>()
            .HasOne<Part>()
            .WithMany()
            .HasForeignKey(tp => tp.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        // SLA -> Tickets (Cascade)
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

        // Quotes -> Tickets (Cascade), Identity (Restrict)
        modelBuilder.Entity<Quote>()
            .HasOne<RepairTicket>()
            .WithMany()
            .HasForeignKey(q => q.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Quote>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(q => q.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // QuoteItems -> Inventory (Part, Restrict), Catalog (Service, Restrict)
        modelBuilder.Entity<QuoteItem>()
            .HasOne<Part>()
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<QuoteItem>()
            .HasOne<Service>()
            .WithMany()
            .HasForeignKey(i => i.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Appointments -> Customers (SetNull), Identity (Restrict), Tickets (ParentTicketId Restrict)
        modelBuilder.Entity<Appointment>()
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Appointment>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.ConfirmedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.HandledByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne<RepairTicket>()
            .WithMany()
            .HasForeignKey(a => a.ParentTicketId)
            .OnDelete(DeleteBehavior.Restrict);

        // Warranty -> Tickets (1:1 Cascade)
        modelBuilder.Entity<Warranty>()
            .HasOne<RepairTicket>()
            .WithOne()
            .HasForeignKey<Warranty>(w => w.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
