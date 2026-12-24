namespace RepairShop.Application.Common.Exceptions;

/// <summary>
/// Ngoại lệ ứng dụng cơ sở biểu thị lỗi xác thực (HTTP 401 Unauthorized).
/// </summary>
public class UnauthorizedAppException : Exception
{
    public UnauthorizedAppException(string message) : base(message) { }
}
