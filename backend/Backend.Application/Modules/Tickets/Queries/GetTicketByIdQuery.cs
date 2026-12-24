using MediatR;
using RepairShop.Application.Common.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Shared.Authorization;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetTicketByIdQuery(Guid TicketId) : IRequest<TicketResponse>;

public class GetTicketByIdQueryHandler(
    IRepairTicketRepository ticketRepository,
    ICustomerLookupContract customerRepository,
    ICurrentUserService currentUser,
    ITicketInvoiceLookup invoiceLookup,
    ITicketReviewLookup reviewLookup)
    : IRequestHandler<GetTicketByIdQuery, TicketResponse>
{
    public async Task<TicketResponse> Handle(GetTicketByIdQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdForQueryAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (currentUser.Role == Roles.Customer)
        {
            var customer = await customerRepository.GetByUserIdAsync(currentUser.UserId!.Value, cancellationToken);
            TicketAccessGuard.EnsureCustomerOwnsTicket(ticket, customer?.Id);
        }
        else if (currentUser.Role == Roles.Technician)
        {
            TicketAccessGuard.EnsureCanAccess(ticket, currentUser);
        }

        var invoice = await invoiceLookup.GetByTicketIdAsync(ticket.Id, cancellationToken);
        var review = await reviewLookup.GetByTicketIdAsync(ticket.Id, cancellationToken);

        return TicketMapper.ToResponse(ticket, invoice, review);
    }
}
