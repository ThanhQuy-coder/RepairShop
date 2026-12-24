using RepairShop.Application.Modules.Inventory.Contracts.DTOs;

namespace RepairShop.Application.Modules.Inventory.Contracts;

public interface IInventoryStockContract
{
    /// <summary>
    /// Khóa giao dịch PostgreSQL pg_advisory_xact_lock theo PartId, kiểm tra tồn kho,
    /// trừ số lượng và ghi nhận InventoryTransaction (Export). BẮT BUỘC gọi bên trong IUnitOfWork transaction.
    /// </summary>
    Task<ExportedPartSnapshotDto> ExportPartForTicketAsync(
        Guid partId,
        int quantity,
        Guid ticketId,
        Guid performedByUserId,
        CancellationToken cancellationToken = default);
}
