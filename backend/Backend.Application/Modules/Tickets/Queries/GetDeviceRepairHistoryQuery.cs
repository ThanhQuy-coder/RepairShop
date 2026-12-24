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

public record GetDeviceRepairHistoryQuery(Guid DeviceId) : IRequest<List<TicketListItemResponse>>;

internal sealed class GetDeviceRepairHistoryQueryHandler(
    IRepairTicketRepository ticketRepository,
    IDeviceLookupContract deviceLookup,
    ICustomerLookupContract customerLookup,
    IUserLookupContract userLookup,
    ICurrentUserService currentUser)
    : IRequestHandler<GetDeviceRepairHistoryQuery, List<TicketListItemResponse>>
{
    public async Task<List<TicketListItemResponse>> Handle(
        GetDeviceRepairHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var device = await deviceLookup.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new NotFoundException("Thiết bị", request.DeviceId);

        if (currentUser.Role == Roles.Customer)
        {
            var customerForAuth = currentUser.UserId is null
                ? null
                : await customerLookup.GetByUserIdAsync(currentUser.UserId.Value, cancellationToken);
            if (customerForAuth is null || customerForAuth.Id != device.CustomerId)
                throw new ForbiddenException("Bạn không có quyền xem lịch sử thiết bị này.");
        }

        var tickets = await ticketRepository.GetByDeviceForHistoryAsync(request.DeviceId);
        if (tickets.Count == 0) return [];

        var customers = await customerLookup.GetSummariesByIdsAsync(
            tickets.Select(t => t.CustomerId).Distinct(), cancellationToken);
        var techIds = tickets.Where(t => t.TechnicianId.HasValue).Select(t => t.TechnicianId!.Value).Distinct().ToList();
        var technicians = techIds.Count > 0
            ? await userLookup.GetSummariesByIdsAsync(techIds, cancellationToken)
            : new Dictionary<Guid, UserSummaryDto>();

        return tickets.Select(ticket =>
        {
            customers.TryGetValue(ticket.CustomerId, out var c);
            string? techName = ticket.TechnicianId.HasValue && technicians.TryGetValue(ticket.TechnicianId.Value, out var u)
                ? u.FullName
                : null;
            return new TicketListItemResponse(
                ticket.Id,
                ticket.TicketCode,
                c?.FullName ?? string.Empty,
                $"{device.Brand} {device.Model}",
                techName,
                ticket.Status.Code,
                ticket.ReceivedAt,
                ticket.IssueReported);
        }).ToList();
    }
}
