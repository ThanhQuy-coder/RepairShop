using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Infrastructure.Persistence.Extensions;

namespace RepairShop.Infrastructure.Modules.Customers.Persistence;

internal sealed class CustomerRepository(ICustomersDbContext context) : ICustomerRepository
{
    public Task<Customer?> GetByIdAsync(Guid id) =>
        context.Customers.WhereNotDeleted().FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<Customer>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
            return Task.FromResult(new List<Customer>());

        return context.Customers.AsNoTracking().WhereNotDeleted().Where(c => idList.Contains(c.Id)).ToListAsync(cancellationToken);
    }

    public Task<Customer?> GetByPhoneAsync(string phone) =>
        context.Customers.WhereNotDeleted().FirstOrDefaultAsync(c => c.Phone == phone);

    public async Task<(List<Customer> Items, int Total)> SearchAsync(string? search, int page, int pageSize)
    {
        var query = context.Customers.WhereNotDeleted();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.FullName.Contains(search) || c.Phone.Contains(search));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task AddAsync(Customer customer) => await context.Customers.AddAsync(customer);

    public void Update(Customer customer) => context.Customers.Update(customer);

    public Task SaveChangesAsync() => context.SaveChangesAsync();

    public Task<Customer?> GetByUserIdAsync(Guid userId) =>
        context.Customers.WhereNotDeleted().FirstOrDefaultAsync(c => c.UserId == userId);

    public Task<Guid?> GetUserIdByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default) =>
        context.Customers
            .AsNoTracking()
            .WhereNotDeleted()
            .Where(customer => customer.Id == customerId)
            .Select(customer => customer.UserId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<Dictionary<string, Guid>> GetIdsByPhonesAsync(
        IEnumerable<string> phones, CancellationToken cancellationToken = default)
    {
        var phoneList = phones.ToList();

        return await context.Customers
            .AsNoTracking()
            .WhereNotDeleted()
            .Where(c => phoneList.Contains(c.Phone))
            .ToDictionaryAsync(c => c.Phone, c => c.Id, cancellationToken);
    }
}
