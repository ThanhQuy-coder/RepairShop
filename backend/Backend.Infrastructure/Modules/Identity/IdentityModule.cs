using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Identity.Persistence;
using RepairShop.Application.Modules.Identity.Services;
using RepairShop.Infrastructure.Modules.Identity.Persistence;
using RepairShop.Infrastructure.Modules.Identity.Services;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddScoped<IIdentityDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IUserLookupContract, UserLookupContractService>();
        return services;
    }
}
