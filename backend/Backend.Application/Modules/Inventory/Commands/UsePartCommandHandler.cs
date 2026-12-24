using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Inventory.DTOs;
using RepairShop.Domain.Modules.Tickets;

namespace RepairShop.Application.Modules.Inventory.Commands;

/// <summary>
/// Sẽ chuyển chính thức sang module Tickets tại MIG-09.
/// Hiện đã sử dụng IInventoryStockContract (kèm PostgreSQL advisory lock chống race condition âm kho).
/// </summary>
internal sealed class UsePartCommandHandler : IRequestHandler<UsePartCommand, UsePartResponse>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly IInventoryStockContract _inventoryStockContract;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UsePartCommandHandler> _logger;

    public UsePartCommandHandler(
        IRepairTicketRepository ticketRepository,
        IInventoryStockContract inventoryStockContract,
        ICurrentUserService currentUser,
        ILogger<UsePartCommandHandler> logger,
        IUnitOfWork unitOfWork)
    {
        _ticketRepository = ticketRepository;
        _inventoryStockContract = inventoryStockContract;
        _currentUser = currentUser;
        _logger = logger;
        _unitOfWork = unitOfWork;
    }

    public async Task<UsePartResponse> Handle(UsePartCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, _currentUser);

        var userId = _currentUser.UserId!.Value;
        TicketPart? newTicketPart = null;
        ExportedPartSnapshotDto? exported = null;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            exported = await _inventoryStockContract.ExportPartForTicketAsync(
                request.PartId, request.Quantity, ticket.Id, userId, cancellationToken);

            newTicketPart = ticket.AddUsedPart(
                exported.PartId, exported.QuantityExported, exported.UnitPrice, exported.CostPrice);
            _ticketRepository.TrackNewTicketPart(newTicketPart);

            await _ticketRepository.SaveChangesAsync();
        }, cancellationToken);

        _logger.LogInformation("Ghi nhận sử dụng {Quantity}x {PartName} cho Ticket {TicketCode}",
            request.Quantity, exported!.PartName, ticket.TicketCode);

        return new UsePartResponse(newTicketPart!.Id, exported.PartName, newTicketPart.Quantity,
            newTicketPart.UnitPriceAtUse, newTicketPart.Subtotal);
    }
}
