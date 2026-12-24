using RepairShop.Application.Modules.Catalog.Contracts.DTOs;

namespace RepairShop.Application.Modules.Catalog.Contracts;

public interface IServiceCatalogContract
{
    Task<ServiceCatalogItemDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, ServiceCatalogItemDto>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<List<ServiceCatalogItemDto>> GetActiveForAdvisoryAsync(
        string deviceType, int limit, CancellationToken cancellationToken = default);
}
