using RepairShop.Domain.Modules.Reviews.Entities;

namespace RepairShop.Application.Modules.Reviews.Persistence;

internal interface IReviewRepository
{
    Task<Review?> GetByIdAsync(Guid id);
    Task<Review?> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task AddAsync(Review review, CancellationToken cancellationToken = default);
    void Update(Review review);
    Task SaveChangesAsync();
}
