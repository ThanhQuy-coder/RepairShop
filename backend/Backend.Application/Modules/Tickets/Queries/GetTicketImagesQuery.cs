using MediatR;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetTicketImagesQuery(Guid TicketId) : IRequest<List<TicketImageResponse>>;
