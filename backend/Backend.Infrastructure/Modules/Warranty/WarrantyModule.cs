using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Warranty.Contracts;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Application.Modules.Warranty.Services;
using RepairShop.Infrastructure.Modules.Warranty.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Warranty;

public static class WarrantyModule
{
    public static IServiceCollection AddWarrantyModule(this IServiceCollection services)
    {
        services.AddScoped<IWarrantyDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IWarrantyRepository, WarrantyRepository>();
        services.AddScoped<IWarrantyPackageRepository, WarrantyPackageRepository>();
        services.AddScoped<IWarrantyCodeGenerator, WarrantyCodeGenerator>();
        services.AddScoped<IWarrantyReadContract, WarrantyReadContractService>();
        return services;
    }
}
