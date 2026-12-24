using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Catalog.Contracts.Ports;
using RepairShop.Application.Modules.Reviews.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Quotes.Enums;
using RepairShop.Domain.Modules.Reviews.Entities;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Reviews.Persistence;

internal sealed class ReviewQueryService(IReadOnlyDbContext readOnlyDb)
    : IReviewQueryService, IServiceRatingLookup
{
    public async Task<(List<ReviewListItem> Items, int Total)> SearchAsync(
        bool? visible, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query =
            from r in readOnlyDb.Set<Review>()
            join c in readOnlyDb.Set<Customer>() on r.CustomerId equals c.Id
            where r.DeletedAt == null
            select new { r, c.FullName };

        if (visible is not null)
            query = query.Where(x => x.r.IsVisible == visible);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ReviewListItem(x.r.Id, x.r.Rating, x.r.Comment, x.FullName, x.r.IsVisible, x.r.CreatedAt))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(ServiceReviewSummary Summary, List<ServiceReviewItem> Items, int Total)> GetByServiceIdAsync(
        Guid serviceId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var baseQuery =
            from r in readOnlyDb.Set<Review>()
            join t in readOnlyDb.Set<RepairTicket>() on r.RepairTicketId equals t.Id
            join st in readOnlyDb.Set<RepairStatus>() on t.StatusId equals st.Id
            join c in readOnlyDb.Set<Customer>() on r.CustomerId equals c.Id
            where r.IsVisible
                  && r.DeletedAt == null
                  && t.DeletedAt == null
                  && st.Code == RepairStatusCodes.Delivered
                  && readOnlyDb.Set<Quote>().Any(q =>
                      q.RepairTicketId == t.Id
                      && q.Status == QuoteStatus.Approved
                      && q.Items.Any(i => i.ServiceId == serviceId))
            select new
            {
                r.Id,
                r.Rating,
                r.Comment,
                CustomerDisplayName = c.FullName,
                r.CreatedAt
            };

        var ratingCounts = await baseQuery
            .GroupBy(x => x.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var distribution = new Dictionary<int, int>
        {
            [5] = 0,
            [4] = 0,
            [3] = 0,
            [2] = 0,
            [1] = 0
        };

        var totalReviews = 0;
        var weightedSum = 0;
        foreach (var rc in ratingCounts)
        {
            if (distribution.ContainsKey(rc.Rating))
                distribution[rc.Rating] = rc.Count;

            totalReviews += rc.Count;
            weightedSum += rc.Rating * rc.Count;
        }

        var averageRating = totalReviews > 0
            ? Math.Round((double)weightedSum / totalReviews, 1)
            : 0.0;

        var items = await baseQuery
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ServiceReviewItem(
                x.Id,
                x.Rating,
                x.Comment,
                x.CustomerDisplayName,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        var summary = new ServiceReviewSummary(serviceId, averageRating, totalReviews, distribution);
        return (summary, items, totalReviews);
    }

    public async Task<Dictionary<Guid, (double AverageRating, int ReviewCount)>> GetServiceRatingStatsAsync(
        IEnumerable<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, (double AverageRating, int ReviewCount)>();

        var distinctServiceReviews =
            (from r in readOnlyDb.Set<Review>()
             join t in readOnlyDb.Set<RepairTicket>() on r.RepairTicketId equals t.Id
             join st in readOnlyDb.Set<RepairStatus>() on t.StatusId equals st.Id
             join q in readOnlyDb.Set<Quote>() on t.Id equals q.RepairTicketId
             join qi in readOnlyDb.Set<QuoteItem>() on q.Id equals qi.QuoteId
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
