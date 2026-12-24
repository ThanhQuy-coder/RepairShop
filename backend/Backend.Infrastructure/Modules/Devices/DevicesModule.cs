using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Devices.Persistence;
using RepairShop.Application.Modules.Devices.Services;
using RepairShop.Infrastructure.Modules.Devices.Persistence;
using RepairShop.Infrastructure.Modules.Devices.Seeders;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Seeders;

namespace RepairShop.Infrastructure.Modules.Devices;

public static class DevicesModule
{
    public static IServiceCollection AddDevicesModule(this IServiceCollection services)
    {
        services.AddScoped<IDevicesDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IDeviceModelRepository, DeviceModelRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IDeviceLookupContract, DeviceLookupContractService>();
        services.AddScoped<IDataSeeder, BrandAndDeviceModelSeeder>();
        return services;
    }
}
