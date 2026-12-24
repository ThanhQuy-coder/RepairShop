using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Customers.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Domain.Modules.Customers.Entities;

namespace RepairShop.Application.Modules.Customers.Services;

internal sealed class CustomerLookupContractService(ICustomerRepository customerRepository) : ICustomerLookupContract
{
    public async Task<CustomerSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id);
        return customer is null ? null : Map(customer);
    }

    public async Task<CustomerSummaryDto?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByPhoneAsync(phone);
        return customer is null ? null : Map(customer);
    }

    public async Task<CustomerSummaryDto?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByUserIdAsync(userId);
        return customer is null ? null : Map(customer);
    }

    public Task<Guid?> GetUserIdByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        customerRepository.GetUserIdByCustomerIdAsync(customerId, cancellationToken);

    public Task<Dictionary<string, Guid>> GetIdsByPhonesAsync(
        IEnumerable<string> phones, CancellationToken cancellationToken = default) =>
        customerRepository.GetIdsByPhonesAsync(phones, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, CustomerSummaryDto>> GetSummariesByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var customers = await customerRepository.GetByIdsAsync(ids, cancellationToken);
        return customers.ToDictionary(c => c.Id, Map);
    }

    private static CustomerSummaryDto Map(Customer c) =>
        new(c.Id, c.UserId, c.FullName, c.Phone, c.Email, c.Address);
}
