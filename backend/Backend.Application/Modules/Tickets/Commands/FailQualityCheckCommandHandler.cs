using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class FailQualityCheckCommandHandler(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser,
    ILogger<FailQualityCheckCommandHandler> logger)
    : IRequestHandler<FailQualityCheckCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(FailQualityCheckCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        var userId = currentUser.UserId!.Value;
        var inRepairStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.InRepair);

        ticket.FailQualityCheck(inRepairStatus, userId, request.FailureReason);

        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await ticketRepository.SaveChangesAsync();

        logger.LogWarning("Ticket {TicketCode} QA KHÔNG ĐẠT: {Reason}, quay lại IN_REPAIR",
            ticket.TicketCode, request.FailureReason);

        return TicketMapper.ToResponse(ticket);
    }
}
