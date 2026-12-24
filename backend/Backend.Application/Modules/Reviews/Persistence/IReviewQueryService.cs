namespace RepairShop.Application.Modules.Reviews.Persistence;

public record ReviewListItem(
    Guid Id,
    int Rating,
    string? Comment,
    string CustomerName,
    bool IsVisible,
    DateTime CreatedAt);

public record ServiceReviewSummary(
    Guid ServiceId,
    double AverageRating,
    int TotalReviews,
    Dictionary<int, int> RatingDistribution);

public record ServiceReviewItem(
    Guid Id,
    int Rating,
    string? Comment,
    string CustomerDisplayName,
    DateTime CreatedAt);

internal interface IReviewQueryService
{
    Task<(List<ReviewListItem> Items, int Total)> SearchAsync(
        bool? visible, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<(ServiceReviewSummary Summary, List<ServiceReviewItem> Items, int Total)> GetByServiceIdAsync(
        Guid serviceId, int page, int pageSize, CancellationToken cancellationToken = default);
}
