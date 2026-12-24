using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class AddRepairNoteCommandHandler(
    IRepairTicketRepository ticketRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<AddRepairNoteCommand, Unit>
{
    public async Task<Unit> Handle(AddRepairNoteCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        ticket.AddNote(request.Note);
        await ticketRepository.SaveChangesAsync();
        return Unit.Value;
    }
}
