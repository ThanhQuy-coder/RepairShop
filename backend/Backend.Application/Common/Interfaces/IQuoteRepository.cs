using RepairShop.Domain.Modules.Quotes;

namespace RepairShop.Application.Common.Interfaces;

public interface IQuoteRepository
{
    Task<Quote?> GetByIdAsync(Guid id);
    Task AddAsync(Quote quote);
    Task SaveChangesAsync();
}
