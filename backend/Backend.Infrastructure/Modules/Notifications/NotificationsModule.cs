using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Notifications.Persistence;
using RepairShop.Infrastructure.Modules.Notifications.Persistence;
using RepairShop.Infrastructure.Modules.Notifications.Services;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Notifications;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddScoped<INotificationsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }
}
