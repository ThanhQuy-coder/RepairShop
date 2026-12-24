using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetDeviceRepairHistoryQuery(Guid DeviceId) : IRequest<List<TicketListItemResponse>>;

internal sealed class GetDeviceRepairHistoryQueryHandler : IRequestHandler<GetDeviceRepairHistoryQuery, List<TicketListItemResponse>>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly IDeviceLookupContract _deviceLookup;
    private readonly ICustomerLookupContract _customerLookup;
    private readonly ICurrentUserService _currentUser;

    public GetDeviceRepairHistoryQueryHandler(
        IRepairTicketRepository ticketRepository,
        IDeviceLookupContract deviceLookup,
        ICustomerLookupContract customerLookup,
        ICurrentUserService currentUser)
    {
        _ticketRepository = ticketRepository;
        _deviceLookup = deviceLookup;
        _customerLookup = customerLookup;
        _currentUser = currentUser;
    }

    public async Task<List<TicketListItemResponse>> Handle(
        GetDeviceRepairHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var device = await _deviceLookup.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new NotFoundException("Thiết bị", request.DeviceId);

        if (_currentUser.Role == Roles.Customer)
        {
            var customer = _currentUser.UserId is null
                ? null
                : await _customerLookup.GetByUserIdAsync(_currentUser.UserId.Value, cancellationToken);
            if (customer is null || customer.Id != device.CustomerId)
                throw new ForbiddenException("Bạn không có quyền xem lịch sử thiết bị này.");
        }

        var tickets = await _ticketRepository.GetByDeviceForHistoryAsync(request.DeviceId);
        return tickets.Select(ticket => new TicketListItemResponse(
            ticket.Id,
            ticket.TicketCode,
            ticket.Customer.FullName,
            $"{ticket.Device.Brand} {ticket.Device.Model}",
            ticket.Technician?.FullName,
            ticket.Status.Code,
            ticket.ReceivedAt,
            ticket.IssueReported)).ToList();
    }
}
