using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Devices.Contracts.DTOs;
using RepairShop.Application.Modules.Devices.Persistence;
using RepairShop.Domain.Modules.Devices.Entities;

namespace RepairShop.Application.Modules.Devices.Services;

internal sealed class DeviceLookupContractService(IDeviceRepository deviceRepository) : IDeviceLookupContract
{
    public async Task<DeviceSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var device = await deviceRepository.GetByIdAsync(id);
        return device is null ? null : Map(device);
    }

    public async Task<IReadOnlyDictionary<Guid, DeviceSummaryDto>> GetSummariesByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var devices = await deviceRepository.GetByIdsAsync(ids, cancellationToken);
        return devices.ToDictionary(d => d.Id, Map);
    }

    private static DeviceSummaryDto Map(Device d) =>
        new(d.Id, d.CustomerId, d.DeviceModelId, d.DeviceType, d.Brand, d.Model, d.SerialNumber);
}
