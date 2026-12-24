using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Billing.Entities;

namespace RepairShop.Infrastructure.Modules.Billing.Persistence;

internal interface IBillingDbContext
{
    DbSet<Invoice> Invoices { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
