using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Identity.Entities;

namespace RepairShop.Infrastructure.Modules.Identity.Persistence;

internal interface IIdentityDbContext
{
    DbSet<Role> Roles { get; }
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
