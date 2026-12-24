using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Content.Persistence;
using RepairShop.Infrastructure.Modules.Content.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Content;

public static class ContentModule
{
    public static IServiceCollection AddContentModule(this IServiceCollection services)
    {
        services.AddScoped<IContentDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IArticleRepository, ArticleRepository>();
        return services;
    }
}
