using MediatR;
using RepairShop.Application.Modules.Tickets.DTOs;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetTicketStatusHistoryQuery(Guid TicketId) 
    : IRequest<List<StatusHistoryResponse>>;
