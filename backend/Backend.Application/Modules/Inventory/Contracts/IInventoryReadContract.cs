using RepairShop.Application.Modules.Inventory.Contracts.DTOs;

namespace RepairShop.Application.Modules.Inventory.Contracts;

public interface IInventoryReadContract
{
    Task<PartSummaryDto?> GetPartByIdAsync(Guid partId, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, PartSummaryDto>> GetPartsByIdsAsync(
        IEnumerable<Guid> partIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, int>> GetStockQuantitiesByPartIdsAsync(
        IEnumerable<Guid> partIds, CancellationToken cancellationToken = default);
    Task<InventoryDashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
    Task<List<PartWithStockDto>> GetActivePartsWithStockAsync(
        string? deviceType, int limit, CancellationToken cancellationToken = default);
}
