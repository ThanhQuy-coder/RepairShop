using MediatR;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record RecordCompletionNotesCommand(Guid TicketId, string CompletionNotes) : IRequest<Unit>;
