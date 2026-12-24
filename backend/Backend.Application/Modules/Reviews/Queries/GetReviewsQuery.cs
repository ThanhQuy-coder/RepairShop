using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Reviews.Persistence;

namespace RepairShop.Application.Modules.Reviews.Queries;

public record ReviewListResponse(List<ReviewListItem> Items, int Total);

public record ServiceReviewListResponse(
    ServiceReviewSummary Summary,
    List<ServiceReviewItem> Items,
    int Total,
    int Page,
    int PageSize);

public record GetReviewsQuery(bool? Visible, int Page = 1, int PageSize = 20) : IRequest<ReviewListResponse>;

public record GetServiceReviewsQuery(Guid ServiceId, int Page = 1, int PageSize = 10) : IRequest<ServiceReviewListResponse>;

internal sealed class GetReviewsQueryHandler(IReviewQueryService reviewQueryService)
    : IRequestHandler<GetReviewsQuery, ReviewListResponse>
{
    public async Task<ReviewListResponse> Handle(
        GetReviewsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var (items, total) = await reviewQueryService.SearchAsync(
            request.Visible, page, pageSize, cancellationToken);
        return new ReviewListResponse(items, total);
    }
}

internal sealed class GetServiceReviewsQueryHandler(
    IReviewQueryService reviewQueryService,
    IServiceCatalogContract? serviceCatalog = null)
    : IRequestHandler<GetServiceReviewsQuery, ServiceReviewListResponse>
{
    public async Task<ServiceReviewListResponse> Handle(
        GetServiceReviewsQuery request, CancellationToken cancellationToken)
    {
        if (serviceCatalog is not null)
        {
            _ = await serviceCatalog.GetByIdAsync(request.ServiceId, cancellationToken)
                ?? throw new NotFoundException("Dịch vụ", request.ServiceId);
        }

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);

        var (summary, items, total) = await reviewQueryService.GetByServiceIdAsync(
            request.ServiceId, page, pageSize, cancellationToken);
        return new ServiceReviewListResponse(summary, items, total, page, pageSize);
    }
}
