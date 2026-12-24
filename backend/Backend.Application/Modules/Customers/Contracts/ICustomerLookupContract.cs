using RepairShop.Application.Modules.Customers.Contracts.DTOs;

namespace RepairShop.Application.Modules.Customers.Contracts;

public interface ICustomerLookupContract
{
    Task<CustomerSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerSummaryDto?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default);
    Task<CustomerSummaryDto?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid?> GetUserIdByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<Dictionary<string, Guid>> GetIdsByPhonesAsync(
        IEnumerable<string> phones, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, CustomerSummaryDto>> GetSummariesByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
}
