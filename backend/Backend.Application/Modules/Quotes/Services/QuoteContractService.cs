using RepairShop.Application.Modules.Quotes.Contracts;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;

namespace RepairShop.Application.Modules.Quotes.Services;

internal sealed class QuoteContractService(IQuoteRepository quoteRepository)
    : IQuoteLookupContract, ITicketQuotesLookup
{
    public async Task<ApprovedQuoteSummaryDto?> GetApprovedByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var approved = await quoteRepository.GetApprovedByTicketIdAsync(ticketId, cancellationToken);
        return approved is null ? null : new ApprovedQuoteSummaryDto(approved.Id, approved.TotalAmount);
    }

    public async Task<PublicQuoteDto?> GetLatestPublicQuoteByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var quotes = await quoteRepository.GetByTicketIdAsync(ticketId, cancellationToken);
        var latest = quotes
            .OrderByDescending(q => q.Version)
            .ThenByDescending(q => q.CreatedAt)
            .FirstOrDefault();

        return latest is null
            ? null
            : new PublicQuoteDto(
                latest.Id,
                latest.Description,
                latest.TotalAmount,
                latest.Status.ToString(),
                latest.Version,
                latest.CreatedAt,
                latest.RejectReason,
                latest.Items
                    .Select(i => new PublicQuoteItemDto(
                        i.Id,
                        i.ItemType.ToString(),
                        i.Description,
                        i.Quantity,
                        i.UnitPrice,
                        i.Subtotal))
                    .ToList());
    }
}
