using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Notifications.Entities;

namespace RepairShop.Infrastructure.Modules.Notifications.Persistence;

internal interface INotificationsDbContext
{
    DbSet<Notification> Notifications { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
