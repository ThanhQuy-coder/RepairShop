namespace RepairShop.Application.Modules.Devices.Contracts.Ports;

/// <summary>
/// Inverted Port do Devices định nghĩa để xác định các thiết bị đang có phiếu sửa chữa mở
/// mà không tạo phụ thuộc ngược từ Devices (Tier 1) sang Tickets (Tier 2).
/// </summary>
public interface IDeviceActiveTicketLookup
{
    Task<HashSet<Guid>> GetDeviceIdsWithActiveTicketAsync(
        IEnumerable<Guid> deviceIds, CancellationToken cancellationToken = default);
}
