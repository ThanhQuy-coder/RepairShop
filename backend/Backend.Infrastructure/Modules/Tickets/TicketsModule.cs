using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Devices.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Application.Modules.Tickets.Services;
using RepairShop.Infrastructure.Modules.Tickets.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Tickets;

public static class TicketsModule
{
    public static IServiceCollection AddTicketsModule(this IServiceCollection services)
    {
        services.AddScoped<ITicketsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IRepairTicketRepository, RepairTicketRepository>();
        services.AddScoped<IRepairStatusRepository, RepairStatusRepository>();
        services.AddScoped<ITicketCodeGenerator, TicketCodeGenerator>();

        services.AddScoped<IDeviceActiveTicketLookup, DeviceActiveTicketLookupService>();
        services.AddScoped<ITicketLookupContract, TicketLookupContractService>();
        services.AddScoped<ITicketWorkflowContract, TicketWorkflowContractService>();
        services.AddScoped<ITicketSlaInfoContract, TicketSlaInfoContractService>();
        services.AddScoped<ITicketTrackingReadContract, TicketTrackingReadContractService>();

        return services;
    }
}
