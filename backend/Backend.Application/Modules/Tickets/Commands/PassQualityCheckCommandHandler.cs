using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class PassQualityCheckCommandHandler(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser,
    ICustomerLookupContract customerRepository,
    IPostCommitEventBuffer postCommitEvents,
    ILogger<PassQualityCheckCommandHandler> logger,
    ITicketInspectionGate inspectionGate)
    : IRequestHandler<PassQualityCheckCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(PassQualityCheckCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        var userId = currentUser.UserId!.Value;

        await inspectionGate.EnsureInspectionsCompleteAsync(ticket.Id, cancellationToken);

        var qaSummary =
            $"[QA - Chức năng] {request.FunctionalCheckNotes}\n" +
            $"[QA - Ngoại hình] {request.CosmeticCheckNotes}\n" +
            $"[QA - Lỗi ban đầu] {request.OriginalIssueResolvedNotes}";
        ticket.AddNote(qaSummary);

        var readyStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.ReadyForPickup);

        ticket.PassQualityCheck(readyStatus, userId, "QA đạt — thiết bị sẵn sàng bàn giao");

        var customerUserId = await customerRepository.GetUserIdByCustomerIdAsync(ticket.CustomerId, cancellationToken);
        if (customerUserId is Guid recipientId)
            postCommitEvents.Enqueue(new TicketReadyForPickupNotificationEvent(ticket.Id, ticket.TicketCode, recipientId));

        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await ticketRepository.SaveChangesAsync();

        logger.LogInformation("Ticket {TicketCode} QA ĐẠT, chuyển READY_FOR_PICKUP", ticket.TicketCode);

        return TicketMapper.ToResponse(ticket);
    }
}
