using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Domain.Modules.Inventory.Entities;
using RepairShop.Infrastructure.Persistence.Extensions;

namespace RepairShop.Infrastructure.Modules.Inventory.Persistence;

internal sealed class PartRepository(IInventoryDbContext context) : IPartRepository
{
    public Task<Part?> GetByIdAsync(Guid id) =>
        context.Parts.WhereNotDeleted().FirstOrDefaultAsync(p => p.Id == id);

    public Task<Part?> GetBySkuAsync(string sku) =>
        context.Parts.WhereNotDeleted().FirstOrDefaultAsync(p => p.Sku == sku);

    public Task<List<Part>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.Distinct().ToList();
        return context.Parts.WhereNotDeleted().Where(p => idList.Contains(p.Id)).ToListAsync();
    }

    public async Task<(List<Part> Items, int Total)> SearchAsync(string? search,
        string? category, int page, int pageSize)
    {
        var query = context.Parts.WhereNotDeleted();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        var total = await query.CountAsync();
        var items = await query.OrderBy(p => p.Name).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();

        return (items, total);
    }

    public async Task<List<Part>> ListAsync(string? search)
    {
        var query = context.Parts.WhereNotDeleted().Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));
        return await query.OrderBy(p => p.Name).Take(50).ToListAsync();
    }

    public Task<List<Part>> GetActiveForAdvisoryAsync(
        string? deviceType, int limit, CancellationToken cancellationToken = default)
    {
        var query = context.Parts.WhereNotDeleted().AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(deviceType))
        {
            var normalized = deviceType.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.CompatibleDeviceType == null ||
                p.CompatibleDeviceType.ToLower() == normalized);
        }

        return query.OrderBy(p => p.Name).Take(limit).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Part part) => await context.Parts.AddAsync(part);

    public void Update(Part part) => context.Parts.Update(part);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
