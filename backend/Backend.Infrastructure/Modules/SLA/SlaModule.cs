using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Infrastructure.Modules.SLA.Persistence;
using RepairShop.Infrastructure.Modules.SLA.Seeders;
using RepairShop.Infrastructure.Modules.SLA.Workers;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Seeders;

namespace RepairShop.Infrastructure.Modules.SLA;

public static class SlaModule
{
    public static IServiceCollection AddSlaModule(this IServiceCollection services)
    {
        services.AddScoped<ISlaDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ISlaPolicyRepository, SlaPolicyRepository>();
        services.AddScoped<ITicketSlaRepository, TicketSlaRepository>();
        services.AddScoped<ISlaQueryService, SlaQueryService>();
        services.AddScoped<IDataSeeder, SlaPolicySeeder>();
        services.AddHostedService<SlaMonitoringWorker>();
        return services;
    }
}
