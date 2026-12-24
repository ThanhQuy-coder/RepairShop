using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Authorization;

internal static class TicketAccessGuard
{
    public static void EnsureCanAccess(RepairTicket ticket, ICurrentUserService currentUser)
    {
        if (currentUser.Role == Roles.Technician && ticket.TechnicianId != currentUser.UserId)
            throw new ForbiddenException("Bạn chỉ được thao tác trên phiếu sửa chữa đã được phân công cho mình.");

        if (currentUser.Role == Roles.Customer)
            throw new ForbiddenException("Khách hàng không có quyền thao tác nghiệp vụ trên phiếu sửa chữa.");
    }

    public static void EnsureCustomerOwnsTicket(RepairTicket ticket, Guid? customerId)
    {
        if (customerId is null || ticket.CustomerId != customerId.Value)
            throw new ForbiddenException("Bạn không có quyền truy cập phiếu sửa chữa này.");
    }
}
