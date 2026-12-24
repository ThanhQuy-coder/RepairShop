using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Devices.Persistence;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Infrastructure.Persistence.Extensions;

namespace RepairShop.Infrastructure.Modules.Devices.Persistence;

internal sealed class DeviceModelRepository(IDevicesDbContext context) : IDeviceModelRepository
{
    public Task<DeviceModel?> GetByIdAsync(Guid id) =>
        context.DeviceModels
            .Include(m => m.Brand)
            .WhereNotDeleted()
            .FirstOrDefaultAsync(m => m.Id == id);

    public Task<DeviceModel?> FindMatchAsync(DeviceType deviceType, string brandName, string modelName)
    {
        var brandNorm = brandName.Trim().ToLower();
        var modelNorm = modelName.Trim().ToLower();
        return context.DeviceModels
            .Include(m => m.Brand)
            .WhereNotDeleted()
            .FirstOrDefaultAsync(m =>
                m.Brand.DeletedAt == null &&
                m.DeviceType == deviceType &&
                m.Brand.Name.ToLower() == brandNorm &&
                m.ModelName.ToLower() == modelNorm);
    }

    public Task<bool> ExistsAsync(Guid brandId, DeviceType deviceType, string modelName, Guid? excludeId = null)
    {
        var normalized = modelName.Trim().ToLower();
        return context.DeviceModels.WhereNotDeleted().AnyAsync(m =>
            m.BrandId == brandId &&
            m.DeviceType == deviceType &&
            m.ModelName.ToLower() == normalized &&
            (!excludeId.HasValue || m.Id != excludeId.Value));
    }

    public async Task<bool> IsReferencedAsync(Guid deviceModelId)
    {
        var model = await GetByIdAsync(deviceModelId);
        if (model is null) return false;

        var brandNameLower = model.Brand.Name.ToLower();
        var modelNameLower = model.ModelName.ToLower();

        return await context.Devices.WhereNotDeleted().AnyAsync(d =>
            d.DeviceModelId == deviceModelId ||
            (d.DeviceType == model.DeviceType &&
             d.Brand.ToLower() == brandNameLower &&
             d.Model.ToLower() == modelNameLower));
    }

    public async Task<(List<DeviceModel> Items, int Total)> SearchAsync(
        DeviceType? deviceType,
        Guid? brandId,
        bool? isActive,
        string? search,
        int page,
        int pageSize)
    {
        var query = context.DeviceModels
            .Include(m => m.Brand)
            .WhereNotDeleted()
            .Where(m => m.Brand.DeletedAt == null);

        if (isActive.HasValue)
        {
            query = query.Where(m => m.IsActive == isActive.Value);
            if (isActive.Value)
            {
                query = query.Where(m => m.Brand.IsActive);
            }
        }

        if (deviceType.HasValue)
        {
            query = query.Where(m => m.DeviceType == deviceType.Value);
        }

        if (brandId.HasValue)
        {
            query = query.Where(m => m.BrandId == brandId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(m =>
                m.ModelName.ToLower().Contains(keyword) ||
                (m.ModelNumber != null && m.ModelNumber.ToLower().Contains(keyword)) ||
                m.Brand.Name.ToLower().Contains(keyword));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(m => m.Brand.Name)
            .ThenBy(m => m.ModelName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task AddAsync(DeviceModel model) => await context.DeviceModels.AddAsync(model);

    public void Update(DeviceModel model) => context.DeviceModels.Update(model);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
