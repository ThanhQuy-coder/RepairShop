using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Catalog.Persistence;
using RepairShop.Domain.Modules.Catalog.Entities;

namespace RepairShop.Infrastructure.Modules.Catalog.Persistence;

internal sealed class ServiceRepository(ICatalogDbContext context) : IServiceRepository
{
    public Task<Service?> GetByIdAsync(Guid id) =>
        context.Services.FirstOrDefaultAsync(s => s.Id == id && s.DeletedAt == null);

    public Task<List<Service>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.Distinct().ToList();
        return context.Services.Where(s => idList.Contains(s.Id) && s.DeletedAt == null).ToListAsync();
    }

    public Task<List<Service>> GetActiveForAdvisoryAsync(
        string deviceType, int limit, CancellationToken cancellationToken = default)
    {
        var normalizedType = (deviceType ?? string.Empty).Trim().ToLowerInvariant();
        return context.Services
            .AsNoTracking()
            .Where(s => s.DeletedAt == null && s.IsActive &&
                        (s.DeviceType == null || s.DeviceType.ToLower() == normalizedType))
            .OrderBy(s => s.Name)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Service> Items, int Total)> SearchAsync(
        bool? isActive,
        int page,
        int pageSize,
        string? deviceType = null,
        string? search = null)
    {
        var query = context.Services.Where(s => s.DeletedAt == null).AsQueryable();
        if (isActive is not null) query = query.Where(s => s.IsActive == isActive);

        if (!string.IsNullOrWhiteSpace(deviceType))
        {
            var dt = deviceType.Trim();
            query = query.Where(s => s.DeviceType == dt);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(keyword) ||
                (s.Description != null && s.Description.ToLower().Contains(keyword)) ||
                (s.DeviceType != null && s.DeviceType.ToLower().Contains(keyword)));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(s => s.DeviceType)
            .ThenBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }

    public async Task AddAsync(Service service) => await context.Services.AddAsync(service);
    public void Update(Service service) => context.Services.Update(service);
    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
