using RepairShop.Application.Modules.Notifications.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Domain.Modules.Notifications.Entities;

namespace RepairShop.Application.Modules.Notifications.Authorization;

internal static class NotificationAccessGuard
{
    public static void EnsureOwnsNotification(Notification notification, Guid currentUserId)
    {
        if (notification.UserId != currentUserId)
            throw new ForbiddenException("Bạn không có quyền truy cập thông báo này.");
    }
}
