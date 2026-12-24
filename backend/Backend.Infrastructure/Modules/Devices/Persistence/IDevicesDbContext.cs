using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Devices.Entities;

namespace RepairShop.Infrastructure.Modules.Devices.Persistence;

internal interface IDevicesDbContext
{
    DbSet<Brand> Brands { get; }
    DbSet<DeviceModel> DeviceModels { get; }
    DbSet<Device> Devices { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
