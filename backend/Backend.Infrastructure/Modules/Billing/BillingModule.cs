using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Billing.Persistence;
using RepairShop.Application.Modules.Billing.Services;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Infrastructure.Modules.Billing.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Billing;

public static class BillingModule
{
    public static IServiceCollection AddBillingModule(this IServiceCollection services)
    {
        services.AddScoped<IBillingDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<ITicketInvoiceLookup, TicketInvoiceLookupService>();
        return services;
    }
}
