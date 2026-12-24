using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Infrastructure.ExternalServices;
using RepairShop.Infrastructure.Identity;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Seeders;
using RepairShop.Infrastructure.Time;
using RepairShop.Shared.Authorization;

namespace RepairShop.Infrastructure;

public static class SharedInfrastructureRegistration
{
    public static IServiceCollection AddSharedInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment = false)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' không tìm thấy trong appsettings.json");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));

            if (isDevelopment)
            {
                options.EnableDetailedErrors();
                options.EnableSensitiveDataLogging();
                options.LogTo(
                    Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information);
            }
        });

        services.AddScoped<IReadOnlyDbContext, ReadOnlyDbContext>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(sp => new ApplicationDbContextInitialiser(
            sp.GetRequiredService<AppDbContext>(),
            sp.GetServices<IDataSeeder>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ApplicationDbContextInitialiser>>()));
        services.AddScoped<IDataSeeder, ReviewSampleSeeder>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IBusinessClock, BusinessClock>();

        services.Configure<CloudinarySettings>(configuration.GetSection(CloudinarySettings.SectionName));
        services.AddScoped<IFileStorageService, CloudinaryFileStorageService>();

        // Authentication & Authorization Policies (shared across HTTP API)
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? throw new InvalidOperationException("Cấu hình Jwt không tìm thấy trong appsettings.");
        var jwtSecret = configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret chưa được cấu hình.");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                RoleClaimType = "role"
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;

                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        context.Token = accessToken;

                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
                policy.RequireRole(Roles.Admin));

            options.AddPolicy(AuthorizationPolicies.StaffOnly, policy =>
                policy.RequireRole(Roles.Admin, Roles.Receptionist, Roles.Technician));

            options.AddPolicy(AuthorizationPolicies.ReceptionistOrAdmin, policy =>
                policy.RequireRole(Roles.Receptionist, Roles.Admin));

            options.AddPolicy(AuthorizationPolicies.TechnicianOrAdmin, policy =>
                policy.RequireRole(Roles.Technician, Roles.Admin));

            options.AddPolicy(AuthorizationPolicies.InventoryViewers, policy =>
                policy.RequireRole(Roles.Technician, Roles.Admin));

            options.AddPolicy(AuthorizationPolicies.CustomerOrReceptionist, policy =>
                policy.RequireRole(Roles.Customer, Roles.Receptionist, Roles.Admin));
        });

        return services;
    }
}
