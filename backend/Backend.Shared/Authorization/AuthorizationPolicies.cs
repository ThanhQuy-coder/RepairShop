namespace RepairShop.Shared.Authorization;

/// <summary>
/// Tên các Policy dùng trong [Authorize(Policy = "...")].
/// Mỗi Policy map tới 1 tổ hợp Role cụ thể trong nghiệp vụ.
/// Đặt trong Backend.Shared để gỡ bỏ phụ thuộc API -> Infrastructure.
/// </summary>
public static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOnly = "StaffOnly";
    public const string ReceptionistOrAdmin = "ReceptionistOrAdmin";
    public const string TechnicianOrAdmin = "TechnicianOrAdmin";
    public const string InventoryViewers = "InventoryViewers";
    public const string CustomerOrReceptionist = "CustomerOrReceptionist";
}
