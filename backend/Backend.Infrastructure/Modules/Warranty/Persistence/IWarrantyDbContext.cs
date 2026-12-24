using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Warranty.Entities;

namespace RepairShop.Infrastructure.Modules.Warranty.Persistence;

internal interface IWarrantyDbContext
{
    DbSet<Domain.Modules.Warranty.Entities.Warranty> Warranties { get; }
    DbSet<WarrantyPackage> WarrantyPackages { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
