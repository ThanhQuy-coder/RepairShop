using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Quotes.Enums;

namespace RepairShop.Infrastructure.Modules.Quotes.Persistence;

internal sealed class QuoteRepository(IQuotesDbContext context) : IQuoteRepository
{
    public Task<Quote?> GetByIdAsync(Guid id) =>
        context.Quotes
            .Include(q => q.Items)
            .FirstOrDefaultAsync(q => q.Id == id);

    public Task<List<Quote>> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Quotes
            .Include(q => q.Items)
            .Where(q => q.RepairTicketId == ticketId)
            .OrderBy(q => q.Version)
            .ToListAsync(cancellationToken);

    public Task<Quote?> GetApprovedByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Quotes
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.RepairTicketId == ticketId && q.Status == QuoteStatus.Approved, cancellationToken);

    public async Task AddAsync(Quote quote) => await context.Quotes.AddAsync(quote);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
