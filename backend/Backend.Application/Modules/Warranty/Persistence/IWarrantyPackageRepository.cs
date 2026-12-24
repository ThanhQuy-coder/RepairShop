using RepairShop.Domain.Modules.Warranty.Entities;

namespace RepairShop.Application.Modules.Warranty.Persistence;

internal interface IWarrantyPackageRepository
{
    Task<WarrantyPackage?> GetByIdAsync(Guid id);
    Task<List<WarrantyPackage>> SearchAsync(bool? isActive);
    Task<bool> IsUsedAsync(Guid id);
    Task AddAsync(WarrantyPackage package);
    void Update(WarrantyPackage package);
    Task SaveChangesAsync();
}
