using RepairShop.Application.Modules.Inventory.Persistence;
using MediatR;

namespace RepairShop.Application.Modules.Inventory.Queries;

public record InventoryDashboardResponse(int TotalParts, int LowStockCount, int OutOfStockCount);

public record GetInventoryDashboardQuery : IRequest<InventoryDashboardResponse>;

internal sealed class GetInventoryDashboardQueryHandler : IRequestHandler<GetInventoryDashboardQuery, InventoryDashboardResponse>
{
    private readonly IPartRepository _partRepository;
    private readonly IInventoryRepository _inventoryRepository;

    public GetInventoryDashboardQueryHandler(IPartRepository partRepository, IInventoryRepository inventoryRepository)
    {
        _partRepository = partRepository;
        _inventoryRepository = inventoryRepository;
    }

    public async Task<InventoryDashboardResponse> Handle(GetInventoryDashboardQuery request, CancellationToken cancellationToken)
    {
        var (parts, total) = await _partRepository.SearchAsync(null, null, 1, 1000);
        var inventories = await _inventoryRepository.GetByPartIdsAsync(parts.Select(p => p.Id), cancellationToken);

        var lowStock = 0;
        var outOfStock = 0;

        foreach (var part in parts)
        {
            inventories.TryGetValue(part.Id, out var inventory);
            var quantity = inventory?.QuantityOnHand ?? 0;

            if (quantity == 0)
                outOfStock++;
            else if (inventory is not null && inventory.IsLowStock(part.MinStockThreshold))
                lowStock++;
        }

        return new InventoryDashboardResponse(total, lowStock, outOfStock);
    }
}