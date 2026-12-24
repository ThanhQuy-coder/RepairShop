using RepairShop.Domain.Modules.SLA.Entities;

namespace RepairShop.Application.Modules.SLA.Persistence;

internal interface ITicketSlaRepository
{
    Task<List<TicketSLA>> GetActiveByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task<List<TicketSLA>> GetActiveBatchForMonitoringAsync(int batchSize, CancellationToken cancellationToken = default);
    Task AddAsync(TicketSLA sla, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
