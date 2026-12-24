using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Infrastructure.AI;
using RepairShop.Infrastructure.Appointments;
using RepairShop.Infrastructure.ExternalServices;
using RepairShop.Infrastructure.Identity;
using RepairShop.Infrastructure.Notifications;
using RepairShop.Infrastructure.Persistence.Repositories;
using RepairShop.Infrastructure.Persistence.Seeders;
using RepairShop.Infrastructure.SLA;

namespace RepairShop.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký các thành phần Infrastructure chưa chuyển sang Add&lt;Module&gt;Module().
    /// Các thành phần dùng chung đã tách sang SharedInfrastructureRegistration.AddSharedInfrastructure().
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment = false)
    {
        // Shared infrastructure (giữ tương thích nếu gọi trực tiếp AddInfrastructure)
        if (!services.Any(d => d.ServiceType == typeof(IUnitOfWork)))
        {
            services.AddSharedInfrastructure(configuration, isDevelopment);
        }

        // Identity (sẽ tách sang IdentityModule ở MIG-03)
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();

        // Content, Catalog, Diagnostics (sẽ tách ở MIG-02)
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IDiagnosisSymptomRepository, DiagnosisSymptomRepository>();

        // Customers & Devices (sẽ tách ở MIG-05)
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IDeviceModelRepository, DeviceModelRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        // Inventory & Notifications (sẽ tách ở MIG-04)
        services.AddScoped<IPartRepository, PartRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationRepository, NotificationRepository>();

        // Tickets, Inspections, Quotes, Billing, Appointments, Warranty, Reviews, SLA, Reports
        services.AddScoped<IRepairTicketRepository, RepairTicketRepository>();
        services.AddScoped<IRepairStatusRepository, RepairStatusRepository>();
        services.AddScoped<ITicketCodeGenerator, TicketCodeGenerator>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IWarrantyCodeGenerator, WarrantyCodeGenerator>();
        services.AddScoped<IReportsQueryService, ReportsQueryService>();
        services.AddScoped<IWarrantyRepository, WarrantyRepository>();
        services.AddScoped<IWarrantyPackageRepository, WarrantyPackageRepository>();
        services.AddScoped<IInspectionRepository, InspectionRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<ITimeSlotConfigRepository, TimeSlotConfigRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<ISlaPolicyRepository, SlaPolicyRepository>();
        services.AddScoped<ISlaQueryService, SlaQueryService>();
        services.AddHostedService<SlaMonitoringWorker>();
        services.AddHostedService<AppointmentNoShowWorker>();

        // Đăng ký TƯỜNG MINH từng IDataSeeder thay cho reflection scan để tránh đăng ký trùng
        // khi từng module tự đăng ký seeder của mình trong Add<Module>Module().
        services.AddScoped<IDataSeeder, BrandAndDeviceModelSeeder>();
        services.AddScoped<IDataSeeder, ServiceCatalogSeeder>();
        services.AddScoped<IDataSeeder, PartSeeder>();
        services.AddScoped<IDataSeeder, DiagnosisSymptomSeeder>();
        services.AddScoped<IDataSeeder, InventorySeeder>();
        services.AddScoped<IDataSeeder, SlaPolicySeeder>();
        services.AddScoped<IDataSeeder, InventoryTransactionSeeder>();
        services.AddScoped<IDataSeeder, ReviewSampleSeeder>();

        // AIAdvisory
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
