using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Catalog.Contracts.Ports;
using RepairShop.Application.Modules.Reviews.Persistence;
using RepairShop.Application.Modules.Reviews.Services;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Infrastructure.Modules.Reviews.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Reviews;

public static class ReviewsModule
{
    public static IServiceCollection AddReviewsModule(this IServiceCollection services)
    {
        services.AddScoped<IReviewsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<ReviewQueryService>();
        services.AddScoped<IReviewQueryService>(sp => sp.GetRequiredService<ReviewQueryService>());
        services.AddScoped<IServiceRatingLookup>(sp => sp.GetRequiredService<ReviewQueryService>());
        services.AddScoped<ITicketReviewLookup, TicketReviewLookupService>();
        return services;
    }
}
