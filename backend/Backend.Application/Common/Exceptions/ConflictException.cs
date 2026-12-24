namespace RepairShop.Application.Common.Exceptions;

/// <summary>
/// Ngoại lệ ứng dụng cơ sở biểu thị xung đột trạng thái/dữ liệu (HTTP 409 Conflict).
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
