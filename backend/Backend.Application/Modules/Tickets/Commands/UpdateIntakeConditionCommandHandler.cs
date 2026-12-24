using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class UpdateIntakeConditionCommandHandler(IRepairTicketRepository ticketRepository)
    : IRequestHandler<UpdateIntakeConditionCommand, Unit>
{
    public async Task<Unit> Handle(UpdateIntakeConditionCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        ticket.RecordIntakeCondition(request.ConditionNotes, request.RiskWarning);

        await ticketRepository.SaveChangesAsync();
        return Unit.Value;
    }
}
