using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Infrastructure.Modules.Tickets.Persistence;

internal sealed class RepairStatusRepository(ITicketsDbContext context) : IRepairStatusRepository
{
    public async Task<RepairStatus> GetByCodeAsync(string code) =>
        await context.RepairStatuses.FirstOrDefaultAsync(s => s.Code == code)
            ?? throw new InvalidOperationException(
                $"RepairStatus với Code '{code}' chưa được seed trong database.");
}
