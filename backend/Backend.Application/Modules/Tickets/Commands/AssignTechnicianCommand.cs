using RepairShop.Application.Modules.Tickets.DTOs;
using MediatR;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record AssignTechnicianCommand(Guid TicketId, Guid TechnicianId, string? Note) : IRequest<TicketResponse>;