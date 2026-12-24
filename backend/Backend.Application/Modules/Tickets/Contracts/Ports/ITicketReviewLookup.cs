namespace RepairShop.Application.Modules.Tickets.Contracts.Ports;

public sealed record TicketReviewDto(
    Guid Id,
    int Rating,
    string? Comment,
    DateTime CreatedAt);

public interface ITicketReviewLookup
{
    Task<TicketReviewDto?> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
}
