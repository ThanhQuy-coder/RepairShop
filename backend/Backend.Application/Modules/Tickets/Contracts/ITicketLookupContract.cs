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

public interface ITicketLookupContract
{
    Task<TicketAccessSummaryDto?> GetAccessSummaryAsync(
        Guid ticketId, CancellationToken cancellationToken = default);

    Task<TicketAccessSummaryDto?> GetAccessSummaryByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default);
}
