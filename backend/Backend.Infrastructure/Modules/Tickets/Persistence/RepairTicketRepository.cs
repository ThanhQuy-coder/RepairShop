using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Shared.Authorization;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence;

internal sealed class RepairTicketRepository(ITicketsDbContext context) : IRepairTicketRepository
{
    public void TrackNewImage(TicketImage image) =>
        context.TrackNewImage(image);

    public void TrackNewStatusHistory(RepairTicketStatusHistory history) =>
        context.TrackNewStatusHistory(history);

    public void TrackNewTicketPart(TicketPart ticketPart) =>
        context.TrackNewTicketPart(ticketPart);

    public Task<RepairTicket?> GetByIdAsync(Guid id) =>
        context.RepairTickets
            .Include(t => t.Status)
            .Include(t => t.TicketParts)
            .Include(t => t.StatusHistories).ThenInclude(h => h.Status)
            .Include(t => t.Images)
            .Include(t => t.WarrantyTickets).ThenInclude(t => t.Status)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == id);

    public Task<RepairTicket?> GetByIdForQueryAsync(Guid id) =>
        context.RepairTickets
            .Include(t => t.Status)
            .Include(t => t.TicketParts)
            .Include(t => t.Images)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

    public async Task<List<RepairTicket>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0) return [];

        return await context.RepairTickets
            .Include(t => t.Status)
            .AsNoTracking()
            .Where(t => idList.Contains(t.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<List<RepairTicket>> GetByCustomerForHistoryAsync(Guid customerId) =>
        GetHistoryQuery().Where(t => t.CustomerId == customerId).ToListAsync();

    public Task<List<RepairTicket>> GetByDeviceForHistoryAsync(Guid deviceId) =>
        GetHistoryQuery().Where(t => t.DeviceId == deviceId).ToListAsync();

    private IQueryable<RepairTicket> GetHistoryQuery() =>
        context.RepairTickets
            .Include(t => t.Status)
            .Include(t => t.StatusHistories).ThenInclude(h => h.Status)
            .AsSplitQuery()
            .AsNoTracking()
            .OrderByDescending(t => t.ReceivedAt);

    public Task<bool> TicketCodeExistsAsync(string ticketCode) =>
        context.RepairTickets.AnyAsync(t => t.TicketCode == ticketCode);

    public async Task AddAsync(RepairTicket ticket)
        => await context.RepairTickets.AddAsync(ticket);

    public Task SaveChangesAsync() => context.SaveChangesAsync();

    public Task<RepairTicket?> GetByTicketCodeForTrackingAsync(string ticketCode) =>
        context.RepairTickets
            .Include(t => t.Status)
            .Include(t => t.StatusHistories).ThenInclude(h => h.Status)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TicketCode == ticketCode);

    public Task<RepairTicket?> GetByTicketCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default) =>
        context.RepairTickets
            .Include(t => t.Status)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TicketCode == ticketCode, cancellationToken);

    public async Task<(List<RepairTicket> Items, int Total)> SearchAsync(
        string? statusCode, Guid? technicianId, Guid? customerId,
        Guid? currentUserId, string? currentUserRole,
        int page, int pageSize)
    {
        var query = context.RepairTickets
            .Include(t => t.Status)
            .AsQueryable();

        if (currentUserRole == Roles.Technician && currentUserId is not null)
            query = query.Where(t => t.TechnicianId == currentUserId);

        if (currentUserRole == Roles.Receptionist && currentUserId is not null)
            query = query.Where(t => t.ReceptionistId == currentUserId);

        if (!string.IsNullOrWhiteSpace(statusCode))
            query = query.Where(t => t.Status.Code == statusCode);

        if (technicianId is not null)
            query = query.Where(t => t.TechnicianId == technicianId);

        if (customerId is not null)
            query = query.Where(t => t.CustomerId == customerId);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(t => t.ReceivedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsSplitQuery()
            .ToListAsync();

        return (items, total);
    }

    public Task<RepairTicket?> GetActiveTicketByDeviceIdAsync(Guid deviceId) =>
        context.RepairTickets
            .Where(t => t.DeviceId == deviceId)
            .Include(t => t.Status)
            .Where(t => t.Status.Code != RepairStatusCodes.Delivered &&
                        t.Status.Code != RepairStatusCodes.ClosedRejected)
            .AsNoTracking()
            .FirstOrDefaultAsync();

    public Task<RepairTicket?> GetWarrantyChildByParentTicketIdAsync(Guid parentTicketId) =>
        context.RepairTickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.ParentTicketId == parentTicketId);

    public async Task<HashSet<Guid>> GetDeviceIdsWithActiveTicketAsync(
        IEnumerable<Guid> deviceIds,
        CancellationToken cancellationToken = default)
    {
        var ids = deviceIds as ICollection<Guid> ?? deviceIds.ToList();
        if (ids.Count == 0) return new HashSet<Guid>();

        var result = await context.RepairTickets
            .Where(t => ids.Contains(t.DeviceId)
                && t.Status.Code != RepairStatusCodes.Delivered
                && t.Status.Code != RepairStatusCodes.ClosedRejected)
            .Select(t => t.DeviceId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return result.ToHashSet();
    }
}
