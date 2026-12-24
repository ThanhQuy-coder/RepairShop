using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Reports.Persistence;
using RepairShop.Infrastructure.Modules.Reports.Persistence;

namespace RepairShop.Infrastructure.Modules.Reports;

public static class ReportsModule
{
    public static IServiceCollection AddReportsModule(this IServiceCollection services)
    {
        services.AddScoped<IReportsQueryService, ReportsQueryService>();
        return services;
    }
}
