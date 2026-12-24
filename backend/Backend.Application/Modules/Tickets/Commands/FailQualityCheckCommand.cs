using MediatR;
using RepairShop.Application.Modules.Tickets.DTOs;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record FailQualityCheckCommand(Guid TicketId, string FailureReason) : IRequest<TicketResponse>;

