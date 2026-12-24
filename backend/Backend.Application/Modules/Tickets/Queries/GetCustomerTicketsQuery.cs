using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Identity.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetCustomerTicketsQuery(Guid CustomerId) : IRequest<List<TicketListItemResponse>>;

internal sealed class GetCustomerTicketsQueryHandler(
    IRepairTicketRepository ticketRepository,
    ICustomerLookupContract customerLookup,
    IDeviceLookupContract deviceLookup,
    IUserLookupContract userLookup,
    ICurrentUserService currentUser)
    : IRequestHandler<GetCustomerTicketsQuery, List<TicketListItemResponse>>
{
    public async Task<List<TicketListItemResponse>> Handle(
        GetCustomerTicketsQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUser.Role == Roles.Customer)
        {
            var customerForAuth = currentUser.UserId is null
                ? null
                : await customerLookup.GetByUserIdAsync(currentUser.UserId.Value, cancellationToken);
            if (customerForAuth is null || customerForAuth.Id != request.CustomerId)
                throw new ForbiddenException("Bạn không có quyền xem lịch sử sửa chữa của khách hàng này.");
        }

        var tickets = await ticketRepository.GetByCustomerForHistoryAsync(request.CustomerId);
        if (tickets.Count == 0) return [];

        var customer = await customerLookup.GetByIdAsync(request.CustomerId, cancellationToken);
        var devices = await deviceLookup.GetSummariesByIdsAsync(
            tickets.Select(t => t.DeviceId).Distinct(), cancellationToken);
        var techIds = tickets.Where(t => t.TechnicianId.HasValue).Select(t => t.TechnicianId!.Value).Distinct().ToList();
        var technicians = techIds.Count > 0
            ? await userLookup.GetSummariesByIdsAsync(techIds, cancellationToken)
            : new Dictionary<Guid, UserSummaryDto>();

        return tickets.Select(ticket =>
        {
            devices.TryGetValue(ticket.DeviceId, out var d);
            string? techName = ticket.TechnicianId.HasValue && technicians.TryGetValue(ticket.TechnicianId.Value, out var u)
                ? u.FullName
                : null;
            return new TicketListItemResponse(
                ticket.Id,
                ticket.TicketCode,
                customer?.FullName ?? string.Empty,
                d is null ? string.Empty : $"{d.Brand} {d.Model}",
                techName,
                ticket.Status.Code,
                ticket.ReceivedAt,
                ticket.IssueReported);
        }).ToList();
    }
}
