using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Domain.Modules.Inventory.Entities;

namespace RepairShop.Application.Modules.Inventory.Persistence;

internal interface IPartRepository
{
    Task<Part?> GetByIdAsync(Guid id);
    Task<Part?> GetBySkuAsync(string sku);
    Task<List<Part>> GetByIdsAsync(IEnumerable<Guid> ids);
    Task<(List<Part> Items, int Total)> SearchAsync(string? search, string? category, int page, int pageSize);
    Task<List<Part>> ListAsync(string? search);
    Task<List<Part>> GetActiveForAdvisoryAsync(
        string? deviceType, int limit, CancellationToken cancellationToken = default);
    Task AddAsync(Part part);
    void Update(Part part);
    Task SaveChangesAsync();
}
