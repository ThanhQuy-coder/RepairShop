using MediatR;
using RepairShop.Application.Modules.Warranty.DTOs;

namespace RepairShop.Application.Modules.Warranty.Commands;

public record CreateWarrantyCommand(Guid TicketId, Guid WarrantyPackageId)
    : IRequest<WarrantyResponse>;
