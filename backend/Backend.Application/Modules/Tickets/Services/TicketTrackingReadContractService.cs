using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Services;

internal sealed class TicketTrackingReadContractService(
    IRepairTicketRepository ticketRepository,
    IDeviceLookupContract deviceLookup)
    : ITicketTrackingReadContract
{
    public async Task<TicketTrackingSummaryDto?> GetTrackingByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByTicketCodeForTrackingAsync(ticketCode);
        if (ticket is null) return null;

        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);
        var label = device is null ? "Thiết bị" : $"{device.Brand} {device.Model}".Trim();

        return new TicketTrackingSummaryDto(
            ticket.Id,
            ticket.TicketCode,
            ticket.DeviceId,
            string.IsNullOrWhiteSpace(label) ? "Thiết bị" : label,
            ticket.Status.Code,
            ticket.Status.Name,
            ticket.StatusHistories
                .OrderBy(h => h.ChangedAt)
                .Select(h => new TicketTrackingHistoryItemDto(h.Status.Code, h.Status.Name, h.ChangedAt))
                .ToList());
    }

    public async Task<List<TicketTrackingSummaryDto>> GetTrackingByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default)
    {
        var tickets = await ticketRepository.GetByCustomerForHistoryAsync(customerId);
        if (tickets.Count == 0) return [];

        var devices = await deviceLookup.GetSummariesByIdsAsync(
            tickets.Select(t => t.DeviceId).Distinct(), cancellationToken);

        return tickets.Select(ticket =>
        {
            devices.TryGetValue(ticket.DeviceId, out var device);
            var label = device is null ? "Thiết bị" : $"{device.Brand} {device.Model}".Trim();
            return new TicketTrackingSummaryDto(
                ticket.Id,
                ticket.TicketCode,
                ticket.DeviceId,
                string.IsNullOrWhiteSpace(label) ? "Thiết bị" : label,
                ticket.Status.Code,
                ticket.Status.Name,
                ticket.StatusHistories
                    .OrderBy(h => h.ChangedAt)
                    .Select(h => new TicketTrackingHistoryItemDto(h.Status.Code, h.Status.Name, h.ChangedAt))
                    .ToList());
        }).ToList();
    }
}
