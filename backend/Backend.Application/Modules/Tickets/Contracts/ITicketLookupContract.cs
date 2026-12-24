using RepairShop.Domain.Common.Enums;

namespace RepairShop.Application.Modules.Tickets.Contracts;

public sealed record TicketAccessSummaryDto(
    Guid TicketId,
    string TicketCode,
    string StatusCode,
    Guid CustomerId,
    Guid? CustomerUserId,
    Guid? TechnicianId,
    DeviceType DeviceType);

public sealed record TicketWarrantyDisplayDto(
    Guid TicketId,
    string TicketCode,
    Guid CustomerId,
    string CustomerName,
    string CustomerPhone,
    Guid DeviceId,
    string DeviceLabel);

public interface ITicketLookupContract
{
    Task<TicketAccessSummaryDto?> GetAccessSummaryAsync(
        Guid ticketId, CancellationToken cancellationToken = default);

    Task<TicketAccessSummaryDto?> GetAccessSummaryByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, TicketWarrantyDisplayDto>> GetWarrantyDisplayByTicketIdsAsync(
        IEnumerable<Guid> ticketIds, CancellationToken cancellationToken = default);

    Task<List<TicketWarrantyDisplayDto>> GetWarrantyDisplayByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default);
}
