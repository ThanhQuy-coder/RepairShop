using RepairShop.Application.Modules.Devices.Contracts.DTOs;

namespace RepairShop.Application.Modules.Devices.Contracts;

public interface IDeviceLookupContract
{
    Task<DeviceSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, DeviceSummaryDto>> GetSummariesByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
}
