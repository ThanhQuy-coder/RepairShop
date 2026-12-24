using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class RecordCompletionNotesCommandHandler(
    IRepairTicketRepository ticketRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<RecordCompletionNotesCommand, Unit>
{
    public async Task<Unit> Handle(RecordCompletionNotesCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        ticket.RecordCompletionNotes(request.CompletionNotes);
        await ticketRepository.SaveChangesAsync();
        return Unit.Value;
    }
}
