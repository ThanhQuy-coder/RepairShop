using RepairShop.Application.Modules.Reviews.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;

namespace RepairShop.Application.Modules.Reviews.Services;

internal sealed class TicketReviewLookupService(IReviewRepository reviewRepository)
    : ITicketReviewLookup
{
    public async Task<TicketReviewDto?> GetByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var review = await reviewRepository.GetByTicketIdAsync(ticketId, cancellationToken);
        return review is null
            ? null
            : new TicketReviewDto(review.Id, review.Rating, review.Comment, review.CreatedAt);
    }
}
