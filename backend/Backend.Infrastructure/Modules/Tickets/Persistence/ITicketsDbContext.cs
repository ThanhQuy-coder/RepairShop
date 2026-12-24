using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence;

internal interface ITicketsDbContext
{
    DbSet<RepairTicket> RepairTickets { get; }
    DbSet<RepairStatus> RepairStatuses { get; }
    DbSet<RepairTicketStatusHistory> RepairTicketStatusHistories { get; }
    DbSet<TicketImage> TicketImages { get; }
    DbSet<TicketPart> TicketParts { get; }

    void TrackNewImage(TicketImage image);
    void TrackNewStatusHistory(RepairTicketStatusHistory history);
    void TrackNewTicketPart(TicketPart ticketPart);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
