using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Catalog.Contracts.Ports;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;

namespace RepairShop.Infrastructure.Persistence.Repositories;

/// <summary>
/// Adapter tạm thời cung cấp điểm đánh giá dịch vụ cho Inverted Port IServiceRatingLookup của Catalog.
/// Sẽ được chuyển chính thức vào module Reviews tại MIG-07.
/// </summary>
internal sealed class TemporaryServiceRatingLookup(AppDbContext context) : IServiceRatingLookup
{
    public async Task<Dictionary<Guid, (double AverageRating, int ReviewCount)>> GetServiceRatingStatsAsync(
        IEnumerable<Guid> serviceIds,
        CancellationToken cancellationToken = default)
    {
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, (double AverageRating, int ReviewCount)>();

        var distinctServiceReviews =
            (from r in context.Reviews
             join t in context.RepairTickets on r.RepairTicketId equals t.Id
             join st in context.RepairStatuses on t.StatusId equals st.Id
             join q in context.Quotes on t.Id equals q.RepairTicketId
             join qi in context.QuoteItems on q.Id equals qi.QuoteId
             where r.IsVisible
                   && r.DeletedAt == null
                   && t.DeletedAt == null
                   && st.Code == RepairStatusCodes.Delivered
                   && q.Status == QuoteStatus.Approved
                   && qi.ServiceId != null
                   && ids.Contains(qi.ServiceId.Value)
             select new
             {
                 ServiceId = qi.ServiceId!.Value,
                 ReviewId = r.Id,
                 r.Rating
             }).Distinct();

        var grouped = await distinctServiceReviews
            .GroupBy(x => x.ServiceId)
            .Select(g => new
            {
                ServiceId = g.Key,
                AverageRating = g.Average(x => (double)x.Rating),
                ReviewCount = g.Count()
            })
            .ToListAsync(cancellationToken);

        return grouped.ToDictionary(
            x => x.ServiceId,
            x => (Math.Round(x.AverageRating, 1), x.ReviewCount));
    }
}
