using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Domain.Modules.Tickets.Exceptions;

public class InvalidTicketTransitionException : DomainException
{
    public InvalidTicketTransitionException(string fromStatus, string toStatus)
        : base($"Không thể chuyển trạng thái phiếu sửa chữa từ '{fromStatus}' sang '{toStatus}'.") { }
}
