using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.AIAdvisory.Services;
using RepairShop.Infrastructure.Modules.AIAdvisory.Services;

namespace RepairShop.Infrastructure.Modules.AIAdvisory;

public static class AiAdvisoryModule
{
    public static IServiceCollection AddAiAdvisoryModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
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
