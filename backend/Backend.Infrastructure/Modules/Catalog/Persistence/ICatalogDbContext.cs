using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Catalog.Entities;

namespace RepairShop.Infrastructure.Modules.Catalog.Persistence;

internal interface ICatalogDbContext
{
    DbSet<Service> Services { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
