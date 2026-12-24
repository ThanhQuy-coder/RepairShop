using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Identity.Persistence;
using RepairShop.Domain.Modules.Identity.Entities;

namespace RepairShop.Infrastructure.Modules.Identity.Persistence;

internal sealed class RoleRepository(IIdentityDbContext context) : IRoleRepository
{
    public Task<Role?> GetByNameAsync(string name) =>
        context.Roles.FirstOrDefaultAsync(r => r.Name == name);
}
