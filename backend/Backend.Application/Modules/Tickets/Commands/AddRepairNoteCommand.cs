using MediatR;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record AddRepairNoteCommand(Guid TicketId, string Note) : IRequest<Unit>;
