using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Common.Interfaces;

namespace RepairShop.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Compatibility wrapper — toàn bộ 18 business modules đã tự đăng ký qua Add&lt;Module&gt;Module() trong Program.cs.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment = false)
    {
        if (!services.Any(d => d.ServiceType == typeof(IUnitOfWork)))
        {
            services.AddSharedInfrastructure(configuration, isDevelopment);
        }

        return services;
    }
}
