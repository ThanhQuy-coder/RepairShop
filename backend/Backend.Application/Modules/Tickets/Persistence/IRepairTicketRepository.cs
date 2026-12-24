using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Application.Modules.Tickets.Persistence;

internal interface IRepairTicketRepository
{
    Task<RepairTicket?> GetByIdAsync(Guid id);
    Task<RepairTicket?> GetByIdForQueryAsync(Guid id);
    Task<List<RepairTicket>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<List<RepairTicket>> GetByCustomerForHistoryAsync(Guid customerId);
    Task<List<RepairTicket>> GetByDeviceForHistoryAsync(Guid deviceId);
    Task<bool> TicketCodeExistsAsync(string ticketCode);
    Task AddAsync(RepairTicket ticket);

    void TrackNewImage(TicketImage image);
    void TrackNewStatusHistory(RepairTicketStatusHistory history);
    void TrackNewTicketPart(TicketPart ticketPart);
    Task<RepairTicket?> GetByTicketCodeForTrackingAsync(string ticketCode);
    Task<RepairTicket?> GetByTicketCodeAsync(string ticketCode, CancellationToken cancellationToken = default);

    Task<(List<RepairTicket> Items, int Total)> SearchAsync(
        string? statusCode, Guid? technicianId, Guid? customerId,
        Guid? currentUserId, string? currentUserRole,
        int page, int pageSize);

    Task SaveChangesAsync();

    Task<RepairTicket?> GetActiveTicketByDeviceIdAsync(Guid deviceId);
    Task<RepairTicket?> GetWarrantyChildByParentTicketIdAsync(Guid parentTicketId);

    Task<HashSet<Guid>> GetDeviceIdsWithActiveTicketAsync(
        IEnumerable<Guid> deviceIds,
        CancellationToken cancellationToken = default);
}
