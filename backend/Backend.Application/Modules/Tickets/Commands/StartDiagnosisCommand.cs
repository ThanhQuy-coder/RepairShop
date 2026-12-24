using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record StartDiagnosisCommand(Guid TicketId) : IRequest<TicketResponse>;

internal sealed class StartDiagnosisCommandHandler(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<StartDiagnosisCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(StartDiagnosisCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        var diagnosingStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.Diagnosing);
        var userId = currentUser.UserId!.Value;

        ticket.StartDiagnosis(diagnosingStatus, userId);

        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());

        await ticketRepository.SaveChangesAsync();

        return TicketMapper.ToResponse(ticket);
    }
}
