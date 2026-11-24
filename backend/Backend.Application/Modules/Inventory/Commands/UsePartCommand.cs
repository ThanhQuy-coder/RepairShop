using MediatR;
using RepairShop.Application.Modules.Inventory.DTOs;

namespace RepairShop.Application.Modules.Inventory.Commands;

public record UsePartCommand(Guid TicketId, Guid PartId, int Quantity) : IRequest<UsePartResponse>;
