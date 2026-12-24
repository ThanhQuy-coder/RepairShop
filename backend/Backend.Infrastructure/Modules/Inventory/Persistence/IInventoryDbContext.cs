using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Inventory.Entities;

namespace RepairShop.Infrastructure.Modules.Inventory.Persistence;

internal interface IInventoryDbContext
{
    DbSet<Part> Parts { get; }
    DbSet<Domain.Modules.Inventory.Entities.Inventory> Inventories { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    Task AcquirePartLockAsync(Guid partId, CancellationToken cancellationToken = default);
    void TrackNewInventoryTransaction(InventoryTransaction transaction);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
