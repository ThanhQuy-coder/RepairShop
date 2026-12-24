using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Identity.Contracts.Events;

/// <summary>
/// Pre-Commit Integration Event phát ra khi tài khoản Customer mới được đăng ký.
/// Module Customers lắng nghe để tự liên kết hồ sơ khách vãng lai trùng SĐT trong cùng giao dịch.
/// </summary>
public sealed record UserRegisteredIntegrationEvent(
    Guid UserId,
    string FullName,
    string Email,
    string? Phone) : IIntegrationEvent;
