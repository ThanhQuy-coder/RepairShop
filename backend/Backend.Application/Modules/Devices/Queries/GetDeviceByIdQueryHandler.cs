using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Devices.Persistence;
using RepairShop.Application.Modules.Devices.DTOs;
using MediatR;

namespace RepairShop.Application.Modules.Devices.Queries;

internal sealed class GetDeviceByIdQueryHandler : IRequestHandler<GetDeviceByIdQuery, DeviceResponse>
{
    private readonly IDeviceRepository _deviceRepository;

    public GetDeviceByIdQueryHandler(IDeviceRepository deviceRepository)
    {
        _deviceRepository = deviceRepository;
    }

    public async Task<DeviceResponse> Handle(GetDeviceByIdQuery request, CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(request.Id)
            ?? throw new NotFoundException("Thiết bị", request.Id);

        return new DeviceResponse(
            device.Id,
            device.CustomerId,
            device.DeviceType.ToString(),
            device.Brand,
            device.Model,
            device.SerialNumber,
            device.CreatedAt,
            false,
            device.DeviceModelId);
    }
}
