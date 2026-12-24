using RepairShop.Domain.Modules.Identity.Entities;

namespace RepairShop.Application.Modules.Identity.Persistence;

internal interface IRoleRepository
{
    Task<Role?> GetByNameAsync(string name);
}
