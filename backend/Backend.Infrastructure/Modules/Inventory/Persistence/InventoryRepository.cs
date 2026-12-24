using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Domain.Modules.Inventory.Entities;

namespace RepairShop.Infrastructure.Modules.Inventory.Persistence;

internal sealed class InventoryRepository(IInventoryDbContext context) : IInventoryRepository
{
    public Task AcquirePartLockAsync(Guid partId, CancellationToken cancellationToken = default) =>
        context.AcquirePartLockAsync(partId, cancellationToken);

    public Task<Domain.Modules.Inventory.Entities.Inventory?> GetByPartIdAsync(Guid partId) =>
        context.Inventories.Include(i => i.Transactions).FirstOrDefaultAsync(i => i.PartId == partId);

    public async Task<Dictionary<Guid, Domain.Modules.Inventory.Entities.Inventory>> GetByPartIdsAsync(
        IEnumerable<Guid> partIds, CancellationToken cancellationToken = default)
    {
        var ids = partIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, Domain.Modules.Inventory.Entities.Inventory>();

        return await context.Inventories
            .AsNoTracking()
            .Where(i => ids.Contains(i.PartId))
            .ToDictionaryAsync(i => i.PartId, cancellationToken);
    }

    public async Task AddAsync(Domain.Modules.Inventory.Entities.Inventory inventory) =>
        await context.Inventories.AddAsync(inventory);

    public void TrackNewTransaction(InventoryTransaction transaction) =>
        context.TrackNewInventoryTransaction(transaction);

    public async Task<(List<InventoryTransactionRawView> Items, int Total)> SearchTransactionsAsync(
        Guid? partId, string? type, DateTime? fromDate, DateTime? toDate, int page, int pageSize)
    {
        // Đã gỡ JOIN chéo bảng Users — tầng Application làm giàu PerformedByName qua IUserLookupContract.
        var query =
            from t in context.InventoryTransactions
            join p in context.Parts on t.PartId equals p.Id
            select new { t, p.Name };

        if (partId is not null) query = query.Where(x => x.t.PartId == partId);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.t.Type.ToString() == type);
        if (fromDate is not null) query = query.Where(x => x.t.CreatedAt >= fromDate);
        if (toDate is not null) query = query.Where(x => x.t.CreatedAt <= toDate);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.t.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new InventoryTransactionRawView(
                x.t.Id, x.t.PartId, x.Name, x.t.Type.ToString(), x.t.Quantity,
                x.t.RelatedTicketId, x.t.PerformedByUserId, x.t.CreatedAt))
            .ToListAsync();

        return (items, total);
    }

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
