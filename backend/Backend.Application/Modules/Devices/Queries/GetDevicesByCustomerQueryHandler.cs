using RepairShop.Application.Modules.Devices.Contracts.Ports;
using RepairShop.Application.Modules.Devices.DTOs;
using RepairShop.Application.Modules.Devices.Persistence;
using MediatR;

namespace RepairShop.Application.Modules.Devices.Queries;

internal sealed class GetDevicesByCustomerQueryHandler : IRequestHandler<GetDevicesByCustomerQuery, List<DeviceResponse>>
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly IDeviceActiveTicketLookup _activeTicketLookup;

    public GetDevicesByCustomerQueryHandler(
        IDeviceRepository deviceRepository,
        IDeviceActiveTicketLookup activeTicketLookup)
    {
        _deviceRepository = deviceRepository;
        _activeTicketLookup = activeTicketLookup;
    }

    public async Task<List<DeviceResponse>> Handle(GetDevicesByCustomerQuery request, CancellationToken cancellationToken)
    {
        var devices = await _deviceRepository.GetByCustomerIdAsync(request.CustomerId);

        var lockedIds = await _activeTicketLookup
            .GetDeviceIdsWithActiveTicketAsync(devices.Select(d => d.Id), cancellationToken);

        return devices.Select(d => new DeviceResponse(
            d.Id,
            d.CustomerId,
            d.DeviceType.ToString(),
            d.Brand,
            d.Model,
            d.SerialNumber,
            d.CreatedAt,
            IsConvertTicket: lockedIds.Contains(d.Id),
            DeviceModelId: d.DeviceModelId)).ToList();
    }
}
