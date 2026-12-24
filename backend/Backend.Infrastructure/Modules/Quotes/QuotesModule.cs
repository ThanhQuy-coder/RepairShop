using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Quotes.Contracts;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Quotes.Services;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Infrastructure.Modules.Quotes.Persistence;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Quotes;

public static class QuotesModule
{
    public static IServiceCollection AddQuotesModule(this IServiceCollection services)
    {
        services.AddScoped<IQuotesDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<QuoteContractService>();
        services.AddScoped<IQuoteLookupContract>(sp => sp.GetRequiredService<QuoteContractService>());
        services.AddScoped<ITicketQuotesLookup>(sp => sp.GetRequiredService<QuoteContractService>());
        return services;
    }
}
