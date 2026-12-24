using Microsoft.Extensions.Logging;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Notifications.Persistence;
using RepairShop.Domain.Modules.Notifications.Entities;

namespace RepairShop.Infrastructure.Modules.Notifications.Services;

internal sealed class NotificationService(
    INotificationRepository repository,
    IUserLookupContract userLookup,
    INotificationPusher pusher,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task CreateAsync(Guid userId, string type, string title, string message,
        string? relatedEntityType = null, Guid? relatedEntityId = null)
    {
        var notification = new Notification(userId, type, title, message, relatedEntityType, relatedEntityId);
        await repository.AddAsync(notification);
        await repository.SaveChangesAsync();

        try
        {
            await pusher.PushToUserAsync(userId, new
            {
                notification.Id,
                notification.Type,
                notification.Title,
                notification.Message,
                notification.RelatedEntityType,
                notification.RelatedEntityId,
                notification.CreatedAt,
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không thể đẩy notification realtime tới user {UserId}.", userId);
        }
    }

    public async Task CreateForRoleAsync(string roleName, string type, string title, string message,
        string? relatedEntityType = null, Guid? relatedEntityId = null)
    {
        var userIds = await userLookup.GetUserIdsByRoleAsync(roleName);
        foreach (var userId in userIds)
            await CreateAsync(userId, type, title, message, relatedEntityType, relatedEntityId);
    }
}
