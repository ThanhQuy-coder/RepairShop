using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class StartQualityCheckCommandHandler(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<StartQualityCheckCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(StartQualityCheckCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        var qaStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.QaTesting);
        var userId = currentUser.UserId!.Value;

        ticket.StartQualityCheck(qaStatus, userId);

        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await ticketRepository.SaveChangesAsync();

        return TicketMapper.ToResponse(ticket);
    }
}
