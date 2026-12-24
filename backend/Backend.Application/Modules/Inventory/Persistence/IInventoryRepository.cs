using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Domain.Modules.Inventory.Entities;

namespace RepairShop.Application.Modules.Inventory.Persistence;

internal interface IInventoryRepository
{
    Task AcquirePartLockAsync(Guid partId, CancellationToken cancellationToken = default);
    Task<Domain.Modules.Inventory.Entities.Inventory?> GetByPartIdAsync(Guid partId);
    Task<Dictionary<Guid, Domain.Modules.Inventory.Entities.Inventory>> GetByPartIdsAsync(
        IEnumerable<Guid> partIds, CancellationToken cancellationToken = default);
    Task AddAsync(Domain.Modules.Inventory.Entities.Inventory inventory);
    void TrackNewTransaction(InventoryTransaction transaction);
    Task<(List<InventoryTransactionRawView> Items, int Total)> SearchTransactionsAsync(
        Guid? partId, string? type, DateTime? fromDate, DateTime? toDate, int page, int pageSize);
    Task SaveChangesAsync();
}

internal sealed record InventoryTransactionRawView(
    Guid Id, Guid PartId, string PartName, string Type, int Quantity,
    Guid? RelatedTicketId, Guid PerformedByUserId, DateTime CreatedAt);
