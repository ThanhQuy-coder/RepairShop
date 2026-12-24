using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Identity.Persistence;
using RepairShop.Domain.Modules.Identity.Entities;

namespace RepairShop.Infrastructure.Modules.Identity.Persistence;

internal sealed class UserRepository(IIdentityDbContext context) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string email) =>
        context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email);

    public Task<User?> GetByPhoneAsync(string phone) =>
        context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Phone == phone);

    public Task<User?> GetByIdAsync(Guid id) =>
        context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);

    public Task<List<User>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
            return Task.FromResult(new List<User>());

        return context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Where(u => idList.Contains(u.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<List<Guid>> GetUserIdsByRoleAsync(string roleName, CancellationToken cancellationToken = default) =>
        context.Users
            .AsNoTracking()
            .Where(u => u.Role.Name == roleName && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(User user) => await context.Users.AddAsync(user);

    public Task SaveChangesAsync() => context.SaveChangesAsync();

    public async Task<(List<User> Items, int Total)> SearchAsync(string? roleName,
        bool? isActive, int page, int pageSize)
    {
        var query = context.Users.Include(u => u.Role).AsQueryable();

        if (!string.IsNullOrWhiteSpace(roleName))
            query = query.Where(u => u.Role.Name == roleName);

        if (isActive is not null)
            query = query.Where(u => u.IsActive == isActive);

        var total = await query.CountAsync();
        var items = await query.OrderBy(u => u.FullName).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();

        return (items, total);
    }
}
