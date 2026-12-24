using RepairShop.Application.Modules.Notifications.Contracts;
namespace RepairShop.Application.Modules.Notifications.Contracts;

public interface INotificationService
{
    Task CreateAsync(Guid userId, string type, string title, string message,
        string? relatedEntityType = null, Guid? relatedEntityId = null);

    Task CreateForRoleAsync(string roleName, string type, string title, string message,
        string? relatedEntityType = null, Guid? relatedEntityId = null);
}
