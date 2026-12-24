using RepairShop.Domain.Modules.Devices.Entities;

namespace RepairShop.Application.Modules.Devices.Persistence;

internal interface IDeviceRepository
{
    Task<Device?> GetByIdAsync(Guid id);
    Task<List<Device>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<List<Device>> GetByCustomerIdAsync(Guid customerId);
    Task AddAsync(Device device);
    void Update(Device device);
    Task SaveChangesAsync();
}
