namespace RepairShop.Shared.Authorization;

/// <summary>
/// Hằng số tên Role — PHẢI khớp chính xác dữ liệu seed ở RoleConfiguration.
/// Đặt trong Backend.Shared để các tầng API, Application, Infrastructure dùng chung
/// mà không tạo phụ thuộc chéo vào Identity hoặc Infrastructure.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Receptionist = "Receptionist";
    public const string Technician = "Technician";
    public const string Customer = "Customer";
}
