using RepairShop.Domain.Modules.Billing;
using RepairShop.Domain.Modules.Reviews;
using RepairShop.Domain.Modules.Tickets;
using RepairShop.Domain.Modules.Warranty;

namespace RepairShop.Application.Common.Interfaces;

public interface IRepairTicketRepository
{
    Task<RepairTicket?> GetByIdAsync(Guid id);
    Task<RepairTicket?> GetByIdForQueryAsync(Guid id);
    Task<List<RepairTicket>> GetByCustomerForHistoryAsync(Guid customerId);
    Task<List<RepairTicket>> GetByDeviceForHistoryAsync(Guid deviceId);
    Task<bool> TicketCodeExistsAsync(string ticketCode);
    Task AddAsync(RepairTicket ticket);

    void TrackNewImage(TicketImage image);
    void TrackNewStatusHistory(RepairTicketStatusHistory history);
    void TrackNewTicketPart(TicketPart ticketPart);
    void TrackNewInvoice(Invoice invoice);
    void TrackNewWarranty(Warranty warranty);
    Task<RepairTicket?> GetByTicketCodeForTrackingAsync(string ticketCode);
    Task<RepairTicket?> GetByTicketCodeForQuoteActionAsync(string ticketCode);

    Task<(List<RepairTicket> Items, int Total)> SearchAsync(
        string? statusCode, Guid? technicianId, Guid? customerId,
        Guid? currentUserId, string? currentUserRole,
        int page, int pageSize);

    Task SaveChangesAsync();

    void TrackNewReview(Review review);

    Task<RepairTicket?> GetActiveTicketByDeviceIdAsync(Guid deviceId);
    Task<RepairTicket?> GetWarrantyChildByParentTicketIdAsync(Guid parentTicketId);

    Task<HashSet<Guid>> GetDeviceIdsWithActiveTicketAsync(
        IEnumerable<Guid> deviceIds,
        CancellationToken cancellationToken = default);
}