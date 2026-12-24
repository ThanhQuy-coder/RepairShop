using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Tickets.Contracts;

namespace RepairShop.Infrastructure.Persistence.Repositories;

/// <summary>
/// Adapter tạm thời cung cấp ITicketLookupContract cho Inspections/Billing/Reviews/Quotes/Warranty.
/// Sẽ được chuyển chính thức vào TicketsModule tại MIG-09.
/// </summary>
internal sealed class TemporaryTicketLookupContract(AppDbContext context) : ITicketLookupContract
{
    public Task<TicketAccessSummaryDto?> GetAccessSummaryAsync(
        Guid ticketId, CancellationToken cancellationToken = default) =>
        (from t in context.RepairTickets.AsNoTracking()
         join s in context.RepairStatuses.AsNoTracking() on t.StatusId equals s.Id
         join c in context.Customers.AsNoTracking() on t.CustomerId equals c.Id
         join d in context.Devices.AsNoTracking() on t.DeviceId equals d.Id
         where t.Id == ticketId
         select new TicketAccessSummaryDto(
             t.Id, t.TicketCode, s.Code, t.CustomerId, c.UserId, t.TechnicianId, d.DeviceType))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<TicketAccessSummaryDto?> GetAccessSummaryByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default) =>
        (from t in context.RepairTickets.AsNoTracking()
         join s in context.RepairStatuses.AsNoTracking() on t.StatusId equals s.Id
         join c in context.Customers.AsNoTracking() on t.CustomerId equals c.Id
         join d in context.Devices.AsNoTracking() on t.DeviceId equals d.Id
         where t.TicketCode == ticketCode
         select new TicketAccessSummaryDto(
             t.Id, t.TicketCode, s.Code, t.CustomerId, c.UserId, t.TechnicianId, d.DeviceType))
        .FirstOrDefaultAsync(cancellationToken);
}
