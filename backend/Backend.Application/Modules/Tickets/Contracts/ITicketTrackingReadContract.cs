namespace RepairShop.Application.Modules.Tickets.Contracts;

public sealed record TicketTrackingHistoryItemDto(
    string StatusCode,
    string StatusName,
    DateTime ChangedAt);

public sealed record TicketTrackingSummaryDto(
    Guid TicketId,
    string TicketCode,
    Guid DeviceId,
    string DeviceLabel,
    string StatusCode,
    string StatusName,
    IReadOnlyList<TicketTrackingHistoryItemDto> StatusHistory);

public interface ITicketTrackingReadContract
{
    Task<TicketTrackingSummaryDto?> GetTrackingByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default);

    Task<List<TicketTrackingSummaryDto>> GetTrackingByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default);
}
