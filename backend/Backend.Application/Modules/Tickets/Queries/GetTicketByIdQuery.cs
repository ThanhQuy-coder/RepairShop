using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetTicketByIdQuery(Guid TicketId) : IRequest<TicketResponse>;

internal sealed class GetTicketByIdQueryHandler(
    IRepairTicketRepository ticketRepository,
    ICustomerLookupContract customerLookup,
    IDeviceLookupContract deviceLookup,
    IInventoryReadContract inventoryRead,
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
            var customerForAuth = await customerLookup.GetByUserIdAsync(currentUser.UserId!.Value, cancellationToken);
            TicketAccessGuard.EnsureCustomerOwnsTicket(ticket, customerForAuth?.Id);
        }
        else if (currentUser.Role == Roles.Technician)
        {
            TicketAccessGuard.EnsureCanAccess(ticket, currentUser);
        }

        var customer = await customerLookup.GetByIdAsync(ticket.CustomerId, cancellationToken);
        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);
        var partIds = ticket.TicketParts.Select(tp => tp.PartId).Distinct().ToList();
        var partsById = partIds.Count > 0
            ? await inventoryRead.GetPartsByIdsAsync(partIds, cancellationToken)
            : new Dictionary<Guid, PartSummaryDto>();

        var invoice = await invoiceLookup.GetByTicketIdAsync(ticket.Id, cancellationToken);
        var review = await reviewLookup.GetByTicketIdAsync(ticket.Id, cancellationToken);

        return TicketMapper.ToResponse(ticket, customer, device, partsById, invoice, review);
    }
}
