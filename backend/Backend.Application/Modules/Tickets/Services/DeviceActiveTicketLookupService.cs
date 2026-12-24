using RepairShop.Application.Modules.Devices.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Services;

internal sealed class DeviceActiveTicketLookupService(IRepairTicketRepository ticketRepository)
    : IDeviceActiveTicketLookup
{
    public Task<HashSet<Guid>> GetDeviceIdsWithActiveTicketAsync(
        IEnumerable<Guid> deviceIds, CancellationToken cancellationToken = default) =>
        ticketRepository.GetDeviceIdsWithActiveTicketAsync(deviceIds, cancellationToken);
}
