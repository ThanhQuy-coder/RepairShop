using System.Text;
using RepairShop.Application.Modules.Identity;
using RepairShop.Infrastructure.Identity;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RepairShop.Domain.Common;
using RepairShop.Infrastructure.ExternalServices;
using RepairShop.Infrastructure.AI;
using RepairShop.Infrastructure.Notifications;
using RepairShop.Infrastructure.SLA;
using RepairShop.Infrastructure.Appointments;
using RepairShop.Infrastructure.Time;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Infrastructure.Persistence.Seeders;

namespace RepairShop.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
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
            }
        );

        services.AddHttpContextAccessor();

        // Authentication
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IDeviceModelRepository, DeviceModelRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IRepairTicketRepository, RepairTicketRepository>();
        services.AddScoped<IRepairStatusRepository, RepairStatusRepository>();
        services.AddScoped<ITicketCodeGenerator, TicketCodeGenerator>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<IPartRepository, PartRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IWarrantyCodeGenerator, WarrantyCodeGenerator>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IReportsQueryService, ReportsQueryService>();
        services.AddScoped<IWarrantyRepository, WarrantyRepository>();
        services.AddScoped<IWarrantyPackageRepository, WarrantyPackageRepository>();
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IDiagnosisSymptomRepository, DiagnosisSymptomRepository>();
        services.AddScoped<IInspectionRepository, InspectionRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<ITimeSlotConfigRepository, TimeSlotConfigRepository>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddSingleton<IBusinessClock, BusinessClock>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ISlaPolicyRepository, SlaPolicyRepository>();
        services.AddScoped<ISlaQueryService, SlaQueryService>();
        services.AddHostedService<SlaMonitoringWorker>();
        services.AddHostedService<AppointmentNoShowWorker>();
        services.AddScoped<ApplicationDbContextInitialiser>();

        foreach (var seederType in typeof(IDataSeeder).Assembly.GetTypes()
             .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDataSeeder).IsAssignableFrom(t)))
        {
            services.AddScoped(typeof(IDataSeeder), seederType);
        }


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

        services.Configure<CloudinarySettings>(configuration.GetSection(CloudinarySettings.SectionName));
        services.AddScoped<IFileStorageService, CloudinaryFileStorageService>();

        services.Configure<AIServiceSettings>(configuration.GetSection(AIServiceSettings.SectionName));
        services.AddScoped<IServiceCatalogQueryService, ServiceCatalogQueryService>();

        var aiSettings = configuration.GetSection(AIServiceSettings.SectionName).Get<AIServiceSettings>()
            ?? throw new InvalidOperationException("Cấu hình AIService chưa được thiết lập trong appsettings.");
        var internalApiKey = configuration["AIService:InternalApiKey"]
            ?? throw new InvalidOperationException("AIService:InternalApiKey chưa được cấu hình (dùng User Secrets).");

        services.AddHttpClient<IAIService, AIServiceClient>(client =>
        {
            client.BaseAddress = new Uri(aiSettings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(aiSettings.TimeoutSeconds);
            client.DefaultRequestHeaders.Add("X-Internal-Api-Key", internalApiKey);
        });

        services.AddSingleton<IAICircuitBreaker, AICircuitBreaker>();

        // Task 4.1 — MAS consultation: timeout riêng (mặc định 20s) vì có 1 LLM call + context lớn.
        services.AddHttpClient<IAIConsultationService, AIConsultationClient>(client =>
        {
            client.BaseAddress = new Uri(aiSettings.BaseUrl);
            var consultTimeout = aiSettings.ConsultTimeoutSeconds > 0
                ? aiSettings.ConsultTimeoutSeconds
                : aiSettings.TimeoutSeconds;
            client.Timeout = TimeSpan.FromSeconds(consultTimeout);
            client.DefaultRequestHeaders.Add("X-Internal-Api-Key", internalApiKey);
        });

        return services;
    }
}
