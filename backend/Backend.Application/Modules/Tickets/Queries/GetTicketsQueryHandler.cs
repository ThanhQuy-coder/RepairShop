using MediatR;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Identity.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Queries;

internal sealed class GetTicketsQueryHandler(
    IRepairTicketRepository ticketRepository,
    ICustomerLookupContract customerLookup,
    IDeviceLookupContract deviceLookup,
    IUserLookupContract userLookup,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTicketsQuery, TicketListResponse>
{
    public async Task<TicketListResponse> Handle(GetTicketsQuery request, CancellationToken cancellationToken)
    {
        var effectiveCustomerId = request.CustomerId;
        if (currentUser.Role == Roles.Customer)
        {
            if (currentUser.UserId is null)
                return new TicketListResponse([], 0);

            var customer = await customerLookup.GetByUserIdAsync(currentUser.UserId.Value, cancellationToken);
            if (customer is null)
                return new TicketListResponse([], 0);

            effectiveCustomerId = customer.Id;
        }

        var (items, total) = await ticketRepository.SearchAsync(
            request.Status, request.TechnicianId, effectiveCustomerId,
            currentUser.UserId, currentUser.Role, request.Page, request.PageSize);

        if (items.Count == 0)
            return new TicketListResponse([], total);

        var customers = await customerLookup.GetSummariesByIdsAsync(
            items.Select(t => t.CustomerId).Distinct(), cancellationToken);
        var devices = await deviceLookup.GetSummariesByIdsAsync(
            items.Select(t => t.DeviceId).Distinct(), cancellationToken);
        var techIds = items.Where(t => t.TechnicianId.HasValue).Select(t => t.TechnicianId!.Value).Distinct().ToList();
        var technicians = techIds.Count > 0
            ? await userLookup.GetSummariesByIdsAsync(techIds, cancellationToken)
            : new Dictionary<Guid, UserSummaryDto>();

        var mapped = items.Select(t =>
        {
            customers.TryGetValue(t.CustomerId, out var c);
            devices.TryGetValue(t.DeviceId, out var d);
            string? techName = t.TechnicianId.HasValue && technicians.TryGetValue(t.TechnicianId.Value, out var u)
                ? u.FullName
                : null;
            return new TicketListItemResponse(
                t.Id, t.TicketCode, c?.FullName ?? string.Empty,
                d is null ? string.Empty : $"{d.Brand} {d.Model}",
                techName, t.Status.Code, t.ReceivedAt, t.IssueReported);
        }).ToList();

        return new TicketListResponse(mapped, total);
    }
}
