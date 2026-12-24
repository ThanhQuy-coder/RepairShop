using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Customers.Entities;

namespace RepairShop.Infrastructure.Modules.Customers.Persistence;

internal interface ICustomersDbContext
{
    DbSet<Customer> Customers { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
