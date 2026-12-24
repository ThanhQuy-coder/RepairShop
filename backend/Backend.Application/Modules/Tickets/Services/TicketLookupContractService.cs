using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common.Enums;

namespace RepairShop.Application.Modules.Tickets.Services;

internal sealed class TicketLookupContractService(
    IRepairTicketRepository ticketRepository,
    ICustomerLookupContract customerLookup,
    IDeviceLookupContract deviceLookup)
    : ITicketLookupContract
{
    public async Task<TicketAccessSummaryDto?> GetAccessSummaryAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByIdForQueryAsync(ticketId);
        if (ticket is null) return null;

        var customer = await customerLookup.GetByIdAsync(ticket.CustomerId, cancellationToken);
        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);

        return new TicketAccessSummaryDto(
            ticket.Id, ticket.TicketCode, ticket.Status.Code,
            ticket.CustomerId, customer?.UserId, ticket.TechnicianId,
            device?.DeviceType ?? DeviceType.Phone);
    }

    public async Task<TicketAccessSummaryDto?> GetAccessSummaryByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByTicketCodeAsync(ticketCode, cancellationToken);
        if (ticket is null) return null;

        var customer = await customerLookup.GetByIdAsync(ticket.CustomerId, cancellationToken);
        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);

        return new TicketAccessSummaryDto(
            ticket.Id, ticket.TicketCode, ticket.Status.Code,
            ticket.CustomerId, customer?.UserId, ticket.TechnicianId,
            device?.DeviceType ?? DeviceType.Phone);
    }

    public async Task<IReadOnlyDictionary<Guid, TicketWarrantyDisplayDto>> GetWarrantyDisplayByTicketIdsAsync(
        IEnumerable<Guid> ticketIds, CancellationToken cancellationToken = default)
    {
        var tickets = await ticketRepository.GetByIdsAsync(ticketIds, cancellationToken);
        if (tickets.Count == 0)
            return new Dictionary<Guid, TicketWarrantyDisplayDto>();

        var customers = await customerLookup.GetSummariesByIdsAsync(
            tickets.Select(t => t.CustomerId).Distinct(), cancellationToken);
        var devices = await deviceLookup.GetSummariesByIdsAsync(
            tickets.Select(t => t.DeviceId).Distinct(), cancellationToken);

        var result = new Dictionary<Guid, TicketWarrantyDisplayDto>(tickets.Count);
        foreach (var t in tickets)
        {
            customers.TryGetValue(t.CustomerId, out var c);
            devices.TryGetValue(t.DeviceId, out var d);
            var label = d is null ? string.Empty : $"{d.Brand} {d.Model}".Trim();
            result[t.Id] = new TicketWarrantyDisplayDto(
                t.Id, t.TicketCode, t.CustomerId, c?.FullName ?? string.Empty,
                c?.Phone ?? string.Empty, t.DeviceId, label);
        }

        return result;
    }

    public async Task<List<TicketWarrantyDisplayDto>> GetWarrantyDisplayByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default)
    {
        var tickets = await ticketRepository.GetByCustomerForHistoryAsync(customerId);
        if (tickets.Count == 0) return [];

        var customer = await customerLookup.GetByIdAsync(customerId, cancellationToken);
        var devices = await deviceLookup.GetSummariesByIdsAsync(
            tickets.Select(t => t.DeviceId).Distinct(), cancellationToken);

        return tickets.Select(t =>
        {
            devices.TryGetValue(t.DeviceId, out var d);
            var label = d is null ? string.Empty : $"{d.Brand} {d.Model}".Trim();
            return new TicketWarrantyDisplayDto(
                t.Id, t.TicketCode, t.CustomerId, customer?.FullName ?? string.Empty,
                customer?.Phone ?? string.Empty, t.DeviceId, label);
        }).ToList();
    }
}
