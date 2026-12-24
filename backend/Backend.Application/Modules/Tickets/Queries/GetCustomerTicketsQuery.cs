using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetCustomerTicketsQuery(Guid CustomerId) : IRequest<List<TicketListItemResponse>>;

internal sealed class GetCustomerTicketsQueryHandler : IRequestHandler<GetCustomerTicketsQuery, List<TicketListItemResponse>>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly ICustomerLookupContract _customerLookup;
    private readonly ICurrentUserService _currentUser;

    public GetCustomerTicketsQueryHandler(
        IRepairTicketRepository ticketRepository,
        ICustomerLookupContract customerLookup,
        ICurrentUserService currentUser)
    {
        _ticketRepository = ticketRepository;
        _customerLookup = customerLookup;
        _currentUser = currentUser;
    }

    public async Task<List<TicketListItemResponse>> Handle(
        GetCustomerTicketsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role == Roles.Customer)
        {
            var customer = _currentUser.UserId is null
                ? null
                : await _customerLookup.GetByUserIdAsync(_currentUser.UserId.Value, cancellationToken);
            if (customer is null || customer.Id != request.CustomerId)
                throw new ForbiddenException("Bạn không có quyền xem lịch sử sửa chữa của khách hàng này.");
        }

        var tickets = await _ticketRepository.GetByCustomerForHistoryAsync(request.CustomerId);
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
