using RepairShop.Application.Modules.AIAdvisory.Services;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts;

namespace RepairShop.Infrastructure.Modules.AIAdvisory.Services;

internal sealed class ServiceCatalogQueryService(
    IServiceCatalogContract serviceCatalogContract,
    IInventoryReadContract inventoryReadContract)
    : IServiceCatalogQueryService
{
    private const int LegacyServiceLimit = 100;
    private const int MasCatalogLimit = 200;

    public async Task<List<CatalogServiceItem>> GetAvailableServicesAsync(string deviceType)
    {
        var services = await serviceCatalogContract.GetActiveForAdvisoryAsync(deviceType, MasCatalogLimit);
        return services
            .Select(s => new CatalogServiceItem(
                s.Id.ToString(),
                s.Name,
                s.DeviceType ?? (deviceType ?? "general"),
                s.BasePrice ?? 0,
                s.Description))
            .ToList();
    }

    public Task<List<CatalogPartItem>> GetAvailablePartsAsync() =>
        QueryPartsAsync(deviceType: null, limit: LegacyServiceLimit);

    public Task<List<CatalogPartItem>> GetAvailablePartsAsync(string? deviceType) =>
        QueryPartsAsync(deviceType, MasCatalogLimit);

    private async Task<List<CatalogPartItem>> QueryPartsAsync(string? deviceType, int limit)
    {
        var parts = await inventoryReadContract.GetActivePartsWithStockAsync(deviceType, limit);
        return parts
            .Select(p => new CatalogPartItem(
                p.Id.ToString(),
                p.Name,
                p.UnitPrice,
                p.CompatibleDeviceType,
                InStock: p.InStock,
                QuantityOnHand: p.QuantityOnHand,
                Category: p.Category))
            .ToList();
    }
}
