using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Quotes.Entities;

namespace RepairShop.Infrastructure.Modules.Quotes.Persistence;

internal interface IQuotesDbContext
{
    DbSet<Quote> Quotes { get; }
    DbSet<QuoteItem> QuoteItems { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
