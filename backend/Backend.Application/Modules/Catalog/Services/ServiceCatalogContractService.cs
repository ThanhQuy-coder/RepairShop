using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Catalog.Contracts.DTOs;
using RepairShop.Application.Modules.Catalog.Persistence;

namespace RepairShop.Application.Modules.Catalog.Services;

internal sealed class ServiceCatalogContractService(IServiceRepository serviceRepository) : IServiceCatalogContract
{
    public async Task<ServiceCatalogItemDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(id);
        return service is null
            ? null
            : new ServiceCatalogItemDto(
                service.Id, service.Name, service.Description, service.BasePrice,
                service.DeviceType, service.ImageUrl, service.IsActive, service.IsDeleted);
    }

    public async Task<IReadOnlyDictionary<Guid, ServiceCatalogItemDto>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var services = await serviceRepository.GetByIdsAsync(ids);
        return services.ToDictionary(
            s => s.Id,
            s => new ServiceCatalogItemDto(
                s.Id, s.Name, s.Description, s.BasePrice,
                s.DeviceType, s.ImageUrl, s.IsActive, s.IsDeleted));
    }

    public async Task<List<ServiceCatalogItemDto>> GetActiveForAdvisoryAsync(
        string deviceType, int limit, CancellationToken cancellationToken = default)
    {
        var services = await serviceRepository.GetActiveForAdvisoryAsync(deviceType, limit, cancellationToken);
        return services.Select(s => new ServiceCatalogItemDto(
            s.Id, s.Name, s.Description, s.BasePrice,
            s.DeviceType, s.ImageUrl, s.IsActive, s.IsDeleted)).ToList();
    }
}
