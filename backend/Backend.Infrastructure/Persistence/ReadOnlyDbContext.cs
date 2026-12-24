using Microsoft.EntityFrameworkCore;

namespace RepairShop.Infrastructure.Persistence;

internal sealed class ReadOnlyDbContext(AppDbContext context) : IReadOnlyDbContext
{
    public IQueryable<TEntity> Set<TEntity>() where TEntity : class =>
        context.Set<TEntity>().AsNoTracking();
}
