using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Inspections.Persistence;
using RepairShop.Application.Modules.Inspections.Services;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Infrastructure.Modules.Inspections.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Inspections;

public static class InspectionsModule
{
    public static IServiceCollection AddInspectionsModule(this IServiceCollection services)
    {
        services.AddScoped<IInspectionsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IInspectionRepository, InspectionRepository>();
        services.AddScoped<ITicketInspectionGate, TicketInspectionGateService>();
        return services;
    }
}
