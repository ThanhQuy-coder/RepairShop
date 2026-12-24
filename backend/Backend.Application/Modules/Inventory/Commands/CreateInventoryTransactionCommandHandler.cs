using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Inventory.Persistence;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Inventory.Enums;

namespace RepairShop.Application.Modules.Inventory.Commands;

internal sealed class CreateInventoryTransactionCommandHandler : IRequestHandler<CreateInventoryTransactionCommand, InventoryTransactionResponse>
{
    private readonly IPartRepository _partRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateInventoryTransactionCommandHandler> _logger;

    public CreateInventoryTransactionCommandHandler(
        IPartRepository partRepository,
        IInventoryRepository inventoryRepository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        ILogger<CreateInventoryTransactionCommandHandler> logger)
    {
        _partRepository = partRepository;
        _inventoryRepository = inventoryRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<InventoryTransactionResponse> Handle(CreateInventoryTransactionCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<TransactionType>(request.Type, ignoreCase: true, out var type)
            || type == TransactionType.Export)
            throw new DomainException("Type chỉ được là 'Import' hoặc 'IncreaseAdjustment' hoặc 'DownwardAdjustment' cho giao dịch thủ công.");

        var isIncrease = request.Type.Equals(TransactionType.IncreaseAdjustment.ToString(), StringComparison.OrdinalIgnoreCase);
        var userId = _currentUser.UserId!.Value;

        InventoryTransactionResponse? response = null;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _inventoryRepository.AcquirePartLockAsync(request.PartId, cancellationToken);

            var part = await _partRepository.GetByIdAsync(request.PartId)
                ?? throw new NotFoundException("Linh kiện", request.PartId);

            var inventory = await _inventoryRepository.GetByPartIdAsync(part.Id)
                ?? throw new NotFoundException("Tồn kho của linh kiện", request.PartId);

            var transaction = type == TransactionType.Import
                ? inventory.RecordImport(request.Quantity, userId)
                : inventory.RecordAdjustment(request.Quantity, isIncrease, userId);

            _inventoryRepository.TrackNewTransaction(transaction);
            await _inventoryRepository.SaveChangesAsync();

            _logger.LogInformation("Ghi nhận {Type} {Quantity} cho Part {PartId}, tồn mới: {NewQuantity}",
                type, request.Quantity, part.Id, inventory.QuantityOnHand);

            response = new InventoryTransactionResponse(transaction.Id, part.Id, type.ToString(),
                request.Quantity, inventory.QuantityOnHand, transaction.CreatedAt);
        }, cancellationToken);

        return response!;
    }
}