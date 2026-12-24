namespace RepairShop.Application.Modules.AIAdvisory.Services;

public record CatalogServiceItem(
    string ServiceId,
    string Name,
    string DeviceType,
    decimal BasePrice,
    string? Description = null);

public record CatalogPartItem(
    string PartId,
    string Name,
    decimal UnitPrice,
    string? CompatibleDeviceType = null,
    bool InStock = true,
    int QuantityOnHand = 0,
    string? Category = null);

internal interface IServiceCatalogQueryService
{
    Task<List<CatalogServiceItem>> GetAvailableServicesAsync(string deviceType);
    Task<List<CatalogPartItem>> GetAvailablePartsAsync();
    Task<List<CatalogPartItem>> GetAvailablePartsAsync(string? deviceType);
}
