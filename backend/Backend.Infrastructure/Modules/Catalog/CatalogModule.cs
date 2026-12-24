using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Catalog.Persistence;
using RepairShop.Application.Modules.Catalog.Services;
using RepairShop.Infrastructure.Modules.Catalog.Persistence;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Seeders;

namespace RepairShop.Infrastructure.Modules.Catalog;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddScoped<ICatalogDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IServiceCatalogContract, ServiceCatalogContractService>();
        services.AddScoped<IDataSeeder, ServiceCatalogSeeder>();
        return services;
    }
}
