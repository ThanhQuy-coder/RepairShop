using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Reviews.Entities;

namespace RepairShop.Infrastructure.Modules.Reviews.Persistence;

internal interface IReviewsDbContext
{
    DbSet<Review> Reviews { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
