using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Devices.Persistence;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Infrastructure.Persistence.Extensions;

namespace RepairShop.Infrastructure.Modules.Devices.Persistence;

internal sealed class DeviceRepository(IDevicesDbContext context) : IDeviceRepository
{
    public Task<Device?> GetByIdAsync(Guid id) =>
        context.Devices.WhereNotDeleted().FirstOrDefaultAsync(d => d.Id == id);

    public async Task<List<Device>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
            return [];

        return await context.Devices
            .AsNoTracking()
            .WhereNotDeleted()
            .Where(d => idList.Contains(d.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<List<Device>> GetByCustomerIdAsync(Guid customerId) =>
        context.Devices.WhereNotDeleted().Where(d => d.CustomerId == customerId).ToListAsync();

    public async Task AddAsync(Device device) => await context.Devices.AddAsync(device);

    public void Update(Device device) => context.Devices.Update(device);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
