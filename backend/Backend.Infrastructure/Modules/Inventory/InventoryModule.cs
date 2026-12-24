using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Application.Modules.Inventory.Services;
using RepairShop.Infrastructure.Modules.Inventory.Persistence;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Seeders;

namespace RepairShop.Infrastructure.Modules.Inventory;

public static class InventoryModule
{
    public static IServiceCollection AddInventoryModule(this IServiceCollection services)
    {
        services.AddScoped<IInventoryDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IPartRepository, PartRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<InventoryContractService>();
        services.AddScoped<IInventoryReadContract>(sp => sp.GetRequiredService<InventoryContractService>());
        services.AddScoped<IInventoryStockContract>(sp => sp.GetRequiredService<InventoryContractService>());
        services.AddScoped<IDataSeeder, PartSeeder>();
        services.AddScoped<IDataSeeder, InventorySeeder>();
        services.AddScoped<IDataSeeder, InventoryTransactionSeeder>();
        return services;
    }
}
