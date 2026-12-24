using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Domain.Modules.Warranty.Entities;
using RepairShop.Infrastructure.Persistence.Extensions;

namespace RepairShop.Infrastructure.Modules.Warranty.Persistence;

internal sealed class WarrantyPackageRepository(IWarrantyDbContext context) : IWarrantyPackageRepository
{
    public Task<WarrantyPackage?> GetByIdAsync(Guid id) =>
        context.WarrantyPackages.WhereNotDeleted().FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<WarrantyPackage>> SearchAsync(bool? isActive)
    {
        var query = context.WarrantyPackages.WhereNotDeleted();
        if (isActive is not null)
            query = query.Where(p => p.IsActive == isActive);
        return query.OrderBy(p => p.DurationMonths).ThenBy(p => p.Name).ToListAsync();
    }

    public Task<bool> IsUsedAsync(Guid id) =>
        context.Warranties.AnyAsync(w => w.WarrantyPackageId == id);

    public async Task AddAsync(WarrantyPackage package) =>
        await context.WarrantyPackages.AddAsync(package);

    public void Update(WarrantyPackage package) => context.WarrantyPackages.Update(package);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
