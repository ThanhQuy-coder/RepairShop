using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class DeliverTicketCommandHandler(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser,
    ICustomerLookupContract customerRepository,
    IPostCommitEventBuffer postCommitEvents,
    ITicketInvoiceLookup invoiceLookup,
    ILogger<DeliverTicketCommandHandler> logger,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeliverTicketCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(DeliverTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        var invoice = await invoiceLookup.GetByTicketIdAsync(ticket.Id, cancellationToken);
        var deliveredStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.Delivered);
        var userId = currentUser.UserId!.Value;
        var customerUserId = await customerRepository.GetUserIdByCustomerIdAsync(ticket.CustomerId, cancellationToken);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            ticket.Deliver(deliveredStatus, userId, invoice is not null, invoice?.PaidAt is not null, request.DeliveryNote);
            ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());

            if (customerUserId is Guid recipientId)
                postCommitEvents.Enqueue(new TicketDeliveredNotificationEvent(ticket.Id, ticket.TicketCode, recipientId));

            await ticketRepository.SaveChangesAsync();
        }, cancellationToken);

        logger.LogInformation("Ticket {TicketCode} đã bàn giao cho khách", ticket.TicketCode);
        return TicketMapper.ToResponse(ticket, invoice: invoice);
    }
}
