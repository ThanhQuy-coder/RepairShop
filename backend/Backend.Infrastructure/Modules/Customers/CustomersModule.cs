using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Application.Modules.Customers.Services;
using RepairShop.Infrastructure.Modules.Customers.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Customers;

public static class CustomersModule
{
    public static IServiceCollection AddCustomersModule(this IServiceCollection services)
    {
        services.AddScoped<ICustomersDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICustomerLookupContract, CustomerLookupContractService>();
        return services;
    }
}
