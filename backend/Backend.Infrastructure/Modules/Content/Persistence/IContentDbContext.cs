using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Content.Entities;

namespace RepairShop.Infrastructure.Modules.Content.Persistence;

internal interface IContentDbContext
{
    DbSet<Article> Articles { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
