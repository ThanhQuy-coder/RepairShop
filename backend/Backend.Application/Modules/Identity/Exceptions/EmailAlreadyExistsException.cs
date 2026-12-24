using RepairShop.Application.Common.Exceptions;

namespace RepairShop.Application.Modules.Identity.Exceptions;

public class EmailAlreadyExistsException : ConflictException
{
    public EmailAlreadyExistsException(string email)
        : base($"Email '{email}' đã được đăng ký.") { }
}
