using RepairShop.Application.Common.Exceptions;

namespace RepairShop.Application.Modules.Identity.Exceptions;

public class InvalidCredentialsException : UnauthorizedAppException
{
    public InvalidCredentialsException()
        : base("Email hoặc mật khẩu không chính xác.") { }
}
