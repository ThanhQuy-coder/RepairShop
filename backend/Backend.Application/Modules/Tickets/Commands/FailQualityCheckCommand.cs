using MediatR;
using RepairShop.Application.Modules.Tickets.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record FailQualityCheckCommand(Guid TicketId, string FailureReason) : IRequest<TicketResponse>;

