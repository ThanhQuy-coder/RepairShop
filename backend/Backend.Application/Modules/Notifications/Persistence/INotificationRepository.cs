using RepairShop.Application.Modules.Notifications.Persistence;
using RepairShop.Domain.Modules.Notifications.Entities;

namespace RepairShop.Application.Modules.Notifications.Persistence;

internal interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id);
    Task<(List<Notification> Items, int Total, int UnreadCount)> GetByUserIdAsync(Guid userId, int page, int pageSize);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task<List<Notification>> GetUnreadByUserIdAsync(Guid userId);
    Task AddAsync(Notification notification);
    void Update(Notification notification);
    Task SaveChangesAsync();
}
