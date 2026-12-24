using RepairShop.Domain.Modules.Customers.Entities;

namespace RepairShop.Application.Modules.Customers.Persistence;

internal interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id);
    Task<List<Customer>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<Customer?> GetByPhoneAsync(string phone);
    Task<(List<Customer> Items, int Total)> SearchAsync(string? search, int page, int pageSize);
    Task AddAsync(Customer customer);
    void Update(Customer customer);
    Task SaveChangesAsync();
    Task<Customer?> GetByUserIdAsync(Guid userId);
    Task<Guid?> GetUserIdByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<Dictionary<string, Guid>> GetIdsByPhonesAsync(
        IEnumerable<string> phones, CancellationToken cancellationToken = default);
}
