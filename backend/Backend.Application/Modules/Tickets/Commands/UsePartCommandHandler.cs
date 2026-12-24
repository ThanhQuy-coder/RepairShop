using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class UsePartCommandHandler(
    IRepairTicketRepository ticketRepository,
    IInventoryStockContract inventoryStockContract,
    ICurrentUserService currentUser,
    ILogger<UsePartCommandHandler> logger,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UsePartCommand, UsePartResponse>
{
    public async Task<UsePartResponse> Handle(UsePartCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        var userId = currentUser.UserId!.Value;
        TicketPart? newTicketPart = null;
        ExportedPartSnapshotDto? exported = null;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            exported = await inventoryStockContract.ExportPartForTicketAsync(
                request.PartId, request.Quantity, ticket.Id, userId, cancellationToken);

            newTicketPart = ticket.AddUsedPart(
                exported.PartId, exported.QuantityExported, exported.UnitPrice, exported.CostPrice);
            ticketRepository.TrackNewTicketPart(newTicketPart);

            await ticketRepository.SaveChangesAsync();
        }, cancellationToken);

        logger.LogInformation("Ghi nhận sử dụng {Quantity}x {PartName} cho Ticket {TicketCode}",
            request.Quantity, exported!.PartName, ticket.TicketCode);

        return new UsePartResponse(newTicketPart!.Id, exported.PartName, newTicketPart.Quantity,
            newTicketPart.UnitPriceAtUse, newTicketPart.Subtotal);
    }
}
