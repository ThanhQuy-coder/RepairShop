using RepairShop.Application.Modules.Notifications.Contracts;
namespace RepairShop.Application.Modules.Notifications.Contracts;

public interface INotificationPusher
{
    Task PushToUserAsync(Guid userId, object payload);
    Task PushToRoleAsync(string role, object payload);
}
