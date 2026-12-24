using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Domain.Modules.Inventory.Exceptions;

namespace RepairShop.Application.Modules.Inventory.Services;

internal sealed class InventoryContractService(
    IPartRepository partRepository,
    IInventoryRepository inventoryRepository)
    : IInventoryReadContract, IInventoryStockContract
{
    public async Task<PartSummaryDto?> GetPartByIdAsync(Guid partId, CancellationToken cancellationToken = default)
    {
        var part = await partRepository.GetByIdAsync(partId);
        return part is null ? null : MapPart(part);
    }

    public async Task<IReadOnlyDictionary<Guid, PartSummaryDto>> GetPartsByIdsAsync(
        IEnumerable<Guid> partIds, CancellationToken cancellationToken = default)
    {
        var parts = await partRepository.GetByIdsAsync(partIds);
        return parts.ToDictionary(p => p.Id, MapPart);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetStockQuantitiesByPartIdsAsync(
        IEnumerable<Guid> partIds, CancellationToken cancellationToken = default)
    {
        var inventories = await inventoryRepository.GetByPartIdsAsync(partIds, cancellationToken);
        return inventories.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.QuantityOnHand);
    }

    public async Task<InventoryDashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var (parts, total) = await partRepository.SearchAsync(null, null, 1, 1000);
        var inventories = await inventoryRepository.GetByPartIdsAsync(parts.Select(p => p.Id), cancellationToken);

        var lowStock = 0;
        var outOfStock = 0;
        foreach (var part in parts)
        {
            inventories.TryGetValue(part.Id, out var inventory);
            var quantity = inventory?.QuantityOnHand ?? 0;
            if (quantity == 0) outOfStock++;
            else if (inventory is not null && inventory.IsLowStock(part.MinStockThreshold)) lowStock++;
        }

        return new InventoryDashboardStatsDto(total, lowStock, outOfStock);
    }

    public async Task<List<PartWithStockDto>> GetActivePartsWithStockAsync(
        string? deviceType, int limit, CancellationToken cancellationToken = default)
    {
        var parts = await partRepository.GetActiveForAdvisoryAsync(deviceType, limit, cancellationToken);
        if (parts.Count == 0)
            return [];

        var inventories = await inventoryRepository.GetByPartIdsAsync(
            parts.Select(p => p.Id), cancellationToken);

        return parts.Select(p =>
        {
            var quantity = inventories.TryGetValue(p.Id, out var inv) ? inv.QuantityOnHand : 0;
            return new PartWithStockDto(
                p.Id, p.Name, p.UnitPrice, p.CompatibleDeviceType,
                InStock: quantity > 0, QuantityOnHand: quantity, Category: p.Category);
        }).ToList();
    }

    public async Task<ExportedPartSnapshotDto> ExportPartForTicketAsync(
        Guid partId,
        int quantity,
        Guid ticketId,
        Guid performedByUserId,
        CancellationToken cancellationToken = default)
    {
        // Chống race condition âm kho bằng PostgreSQL transaction-scoped advisory lock (0 đổi schema!)
        await inventoryRepository.AcquirePartLockAsync(partId, cancellationToken);

        var part = await partRepository.GetByIdAsync(partId)
            ?? throw new NotFoundException("Linh kiện", partId);

        var inventory = await inventoryRepository.GetByPartIdAsync(part.Id)
            ?? throw new NotFoundException("Tồn kho của linh kiện", part.Id);

        var transaction = inventory.RecordAutoExport(quantity, ticketId, performedByUserId);
        if (transaction is null)
            throw new InsufficientStockException(part.Name, quantity, inventory.QuantityOnHand);

        inventoryRepository.TrackNewTransaction(transaction);

        return new ExportedPartSnapshotDto(
            part.Id,
            part.Name,
            part.Sku,
            part.UnitPrice,
            part.CostPrice,
            quantity,
            inventory.QuantityOnHand);
    }

    private static PartSummaryDto MapPart(RepairShop.Domain.Modules.Inventory.Entities.Part part) =>
        new(
            part.Id,
            part.Name,
            part.Sku,
            part.Category,
            part.CompatibleDeviceType,
            part.CostPrice,
            part.UnitPrice,
            part.Unit,
            part.MinStockThreshold,
            part.IsActive,
            part.IsDeleted);
}
