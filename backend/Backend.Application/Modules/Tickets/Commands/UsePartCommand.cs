using MediatR;
using RepairShop.Application.Modules.Tickets.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record UsePartCommand(Guid TicketId, Guid PartId, int Quantity) : IRequest<UsePartResponse>;
