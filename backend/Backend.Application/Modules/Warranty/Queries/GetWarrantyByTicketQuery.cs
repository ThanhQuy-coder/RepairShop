using MediatR;
using RepairShop.Application.Modules.Warranty.DTOs;

namespace RepairShop.Application.Modules.Warranty.Queries;

public record GetWarrantyByTicketQuery(Guid TicketId) : IRequest<WarrantyResponse>;
