using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Notifications.Persistence;
using RepairShop.Domain.Modules.Notifications.Entities;

namespace RepairShop.Infrastructure.Modules.Notifications.Persistence;

internal sealed class NotificationRepository(INotificationsDbContext context) : INotificationRepository
{
    public Task<Notification?> GetByIdAsync(Guid id) =>
        context.Notifications.FirstOrDefaultAsync(n => n.Id == id);

    public async Task<(List<Notification> Items, int Total, int UnreadCount)> GetByUserIdAsync(Guid userId, int page, int pageSize)
    {
        var query = context.Notifications.Where(n => n.UserId == userId);

        var total = await query.CountAsync();
        var unreadCount = await query.CountAsync(n => !n.IsRead);

        var items = await query.OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return (items, total, unreadCount);
    }

    public Task<int> GetUnreadCountAsync(Guid userId) =>
        context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public Task<List<Notification>> GetUnreadByUserIdAsync(Guid userId) =>
        context.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();

    public async Task AddAsync(Notification notification) => await context.Notifications.AddAsync(notification);
    public void Update(Notification notification) => context.Notifications.Update(notification);
    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
