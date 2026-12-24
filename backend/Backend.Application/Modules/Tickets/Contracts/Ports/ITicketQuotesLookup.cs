using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Contracts.Ports;

public interface ITicketQuotesLookup
{
    Task<PublicQuoteDto?> GetLatestPublicQuoteByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default);
}
