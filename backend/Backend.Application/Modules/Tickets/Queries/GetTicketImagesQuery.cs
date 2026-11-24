using MediatR;
using RepairShop.Application.Modules.Tickets.Commands;

namespace RepairShop.Application.Modules.Tickets.Queries;

public record GetTicketImagesQuery(Guid TicketId) : IRequest<List<TicketImageResponse>>;
