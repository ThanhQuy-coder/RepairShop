using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Diagnostics.Contracts;
using RepairShop.Application.Modules.Diagnostics.Persistence;
using RepairShop.Application.Modules.Diagnostics.Services;
using RepairShop.Infrastructure.Modules.Diagnostics.Persistence;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Seeders;

namespace RepairShop.Infrastructure.Modules.Diagnostics;

public static class DiagnosticsModule
{
    public static IServiceCollection AddDiagnosticsModule(this IServiceCollection services)
    {
        services.AddScoped<IDiagnosticsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IDiagnosisSymptomRepository, DiagnosisSymptomRepository>();
        services.AddScoped<IDiagnosisSymptomContract, DiagnosisSymptomContractService>();
        services.AddScoped<IDataSeeder, DiagnosisSymptomSeeder>();
        return services;
    }
}
