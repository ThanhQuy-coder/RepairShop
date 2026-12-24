using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Domain.Modules.SLA.Entities;
using RepairShop.Domain.Modules.SLA.Enums;

namespace RepairShop.Infrastructure.Modules.SLA.Persistence;

internal sealed class TicketSlaRepository(ISlaDbContext context) : ITicketSlaRepository
{
    public async Task<List<TicketSLA>> GetActiveByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var dbActive = await context.TicketSLAs
            .Where(sla => sla.RepairTicketId == ticketId && sla.Status != SLAStatus.Completed)
            .ToListAsync(cancellationToken);

        // Bao gồm cả các TicketSLA vừa Added trong cùng SaveChanges batch (ví dụ ReviewSampleSeeder).
        var localActive = context.TicketSLAs.Local
            .Where(sla => sla.RepairTicketId == ticketId && sla.Status != SLAStatus.Completed);

        return dbActive
            .Concat(localActive)
            .DistinctBy(sla => sla.Id)
            .ToList();
    }

    public Task<List<TicketSLA>> GetActiveBatchForMonitoringAsync(
        int batchSize, CancellationToken cancellationToken = default)
        => context.TicketSLAs
            .Where(x => x.Status != SLAStatus.Completed)
            .OrderBy(x => x.DueAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public Task AddAsync(TicketSLA sla, CancellationToken cancellationToken = default)
        => context.TicketSLAs.AddAsync(sla, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);
}
