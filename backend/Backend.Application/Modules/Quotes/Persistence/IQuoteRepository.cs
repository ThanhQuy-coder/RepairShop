using RepairShop.Domain.Modules.Quotes.Entities;

namespace RepairShop.Application.Modules.Quotes.Persistence;

internal interface IQuoteRepository
{
    Task<Quote?> GetByIdAsync(Guid id);
    Task<List<Quote>> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task<Quote?> GetApprovedByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task AddAsync(Quote quote);
    Task SaveChangesAsync();
}
