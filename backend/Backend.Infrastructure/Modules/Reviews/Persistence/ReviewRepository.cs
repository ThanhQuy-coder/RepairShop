using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Reviews.Persistence;
using RepairShop.Domain.Modules.Reviews.Entities;

namespace RepairShop.Infrastructure.Modules.Reviews.Persistence;

internal sealed class ReviewRepository(IReviewsDbContext context) : IReviewRepository
{
    public Task<Review?> GetByIdAsync(Guid id) =>
        context.Reviews.FirstOrDefaultAsync(r => r.Id == id);

    public Task<Review?> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Reviews.AsNoTracking().FirstOrDefaultAsync(r => r.RepairTicketId == ticketId, cancellationToken);

    public Task<bool> ExistsByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Reviews.AnyAsync(r => r.RepairTicketId == ticketId, cancellationToken);

    public async Task AddAsync(Review review, CancellationToken cancellationToken = default) =>
        await context.Reviews.AddAsync(review, cancellationToken);

    public void Update(Review review) => context.Reviews.Update(review);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
