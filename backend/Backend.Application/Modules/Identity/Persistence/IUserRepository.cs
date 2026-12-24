using RepairShop.Domain.Modules.Identity.Entities;

namespace RepairShop.Application.Modules.Identity.Persistence;

internal interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByPhoneAsync(string phone);
    Task<User?> GetByIdAsync(Guid id);
    Task<List<User>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetUserIdsByRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task AddAsync(User user);
    Task SaveChangesAsync();
    Task<(List<User> Items, int Total)> SearchAsync(string? roleName,
        bool? isActive, int page, int pageSize);
}
