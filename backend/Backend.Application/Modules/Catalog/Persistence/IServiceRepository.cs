using RepairShop.Domain.Modules.Catalog.Entities;

namespace RepairShop.Application.Modules.Catalog.Persistence;

internal interface IServiceRepository
{
    Task<Service?> GetByIdAsync(Guid id);
    Task<List<Service>> GetByIdsAsync(IEnumerable<Guid> ids);
    Task<List<Service>> GetActiveForAdvisoryAsync(string deviceType, int limit, CancellationToken cancellationToken = default);
    Task<(List<Service> Items, int Total)> SearchAsync(
        bool? isActive,
        int page,
        int pageSize,
        string? deviceType = null,
        string? search = null);
    Task AddAsync(Service service);
    void Update(Service service);
    Task SaveChangesAsync();
}
