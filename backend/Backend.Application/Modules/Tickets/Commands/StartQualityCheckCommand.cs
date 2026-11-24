using MediatR;
using RepairShop.Application.Modules.Tickets.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record StartQualityCheckCommand(Guid TicketId) : IRequest<TicketResponse>;
