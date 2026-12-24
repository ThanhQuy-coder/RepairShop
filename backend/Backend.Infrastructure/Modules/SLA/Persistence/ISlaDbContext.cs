using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.SLA.Entities;

namespace RepairShop.Infrastructure.Modules.SLA.Persistence;

internal interface ISlaDbContext
{
    DbSet<SLAPolicy> SLAPolicies { get; }
    DbSet<TicketSLA> TicketSLAs { get; }
    void SetSeedAuditFields(SLAPolicy policy, Guid id, DateTime createdAt, DateTime? updatedAt);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
