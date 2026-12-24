using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence;

internal sealed class TicketCodeGenerator(ITicketsDbContext context) : ITicketCodeGenerator
{
    private const int MaxRetry = 5;

    public async Task<string> GenerateUniqueCodeAsync()
    {
        for (var attempt = 0; attempt < MaxRetry; attempt++)
        {
            var code = $"RT-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            var exists = await context.RepairTickets.AnyAsync(t => t.TicketCode == code);
            if (!exists)
                return code;
        }

        return $"RT-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
    }
}
