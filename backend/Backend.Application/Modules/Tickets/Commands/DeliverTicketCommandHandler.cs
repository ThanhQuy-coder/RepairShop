using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Tickets;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Domain.Common;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public class DeliverTicketCommandHandler(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser,
    ICustomerLookupContract customerRepository,
    INotificationService notificationService,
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

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            ticket.Deliver(deliveredStatus, userId, invoice is not null, invoice?.PaidAt is not null, request.DeliveryNote);
            ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());

            await ticketRepository.SaveChangesAsync();
        }, cancellationToken);

        await TicketNotificationHelper.NotifyCustomerIfLinkedAsync(
            customerRepository, notificationService, ticket.CustomerId,
            "TicketDelivered", "Đã bàn giao thiết bị",
            $"Phiếu {ticket.TicketCode} đã được bàn giao. Cảm ơn bạn đã sử dụng dịch vụ!", ticket.Id);

        logger.LogInformation("Ticket {TicketCode} đã bàn giao cho khách", ticket.TicketCode);
        return TicketMapper.ToResponse(ticket, invoice: invoice);
    }
}
