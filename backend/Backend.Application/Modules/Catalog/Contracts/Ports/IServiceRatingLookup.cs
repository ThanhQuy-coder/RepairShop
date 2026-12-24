namespace RepairShop.Application.Modules.Catalog.Contracts.Ports;

/// <summary>
/// Inverted Port do module Catalog định nghĩa để lấy điểm đánh giá trung bình từ module Reviews
/// mà không tạo phụ thuộc từ Catalog (Tier 0) sang Reviews (Tier 3).
/// </summary>
public interface IServiceRatingLookup
{
    Task<Dictionary<Guid, (double AverageRating, int ReviewCount)>> GetServiceRatingStatsAsync(
        IEnumerable<Guid> serviceIds,
        CancellationToken cancellationToken = default);
}
