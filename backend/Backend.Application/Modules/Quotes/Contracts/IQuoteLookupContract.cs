namespace RepairShop.Application.Modules.Quotes.Contracts;

public sealed record ApprovedQuoteSummaryDto(Guid QuoteId, decimal TotalAmount);

public interface IQuoteLookupContract
{
    Task<ApprovedQuoteSummaryDto?> GetApprovedByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default);
}
