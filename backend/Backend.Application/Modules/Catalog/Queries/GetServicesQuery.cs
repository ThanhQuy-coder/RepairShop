using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Catalog.Contracts.Ports;
using RepairShop.Application.Modules.Catalog.DTOs;
using RepairShop.Application.Modules.Catalog.Persistence;

namespace RepairShop.Application.Modules.Catalog.Queries;

public record GetServicesQuery(
    bool? IsActive,
    int Page = 1,
    int PageSize = 50,
    string? DeviceType = null,
    string? Search = null) : IRequest<ServiceListResponse>;

internal sealed class GetServicesQueryHandler : IRequestHandler<GetServicesQuery, ServiceListResponse>
{
    private readonly IServiceRepository _serviceRepository;
    private readonly IServiceRatingLookup _ratingLookup;

    public GetServicesQueryHandler(
        IServiceRepository serviceRepository,
        IServiceRatingLookup ratingLookup)
    {
        _serviceRepository = serviceRepository;
        _ratingLookup = ratingLookup;
    }

    public async Task<ServiceListResponse> Handle(GetServicesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);

        var (items, total) = await _serviceRepository.SearchAsync(
            request.IsActive,
            page,
            pageSize,
            request.DeviceType,
            request.Search);

        var ratingStats = await _ratingLookup.GetServiceRatingStatsAsync(items.Select(s => s.Id), cancellationToken);

        var responses = items.Select(s =>
        {
            var (avgRating, reviewCount) = ratingStats.GetValueOrDefault(s.Id, (0.0, 0));
            return new ServiceResponse(
                s.Id,
                s.Name,
                s.Description,
                s.BasePrice,
                s.DeviceType,
                s.IsActive,
                s.ImageUrl,
                avgRating,
                reviewCount);
        }).ToList();

        return new ServiceListResponse(responses, total);
    }
}

public record GetServiceByIdQuery(Guid Id) : IRequest<ServiceResponse>;

internal sealed class GetServiceByIdQueryHandler : IRequestHandler<GetServiceByIdQuery, ServiceResponse>
{
    private readonly IServiceRepository _serviceRepository;
    private readonly IServiceRatingLookup _ratingLookup;

    public GetServiceByIdQueryHandler(
        IServiceRepository serviceRepository,
        IServiceRatingLookup ratingLookup)
    {
        _serviceRepository = serviceRepository;
        _ratingLookup = ratingLookup;
    }

    public async Task<ServiceResponse> Handle(GetServiceByIdQuery request, CancellationToken cancellationToken)
    {
        var service = await _serviceRepository.GetByIdAsync(request.Id)
            ?? throw new NotFoundException("Dịch vụ", request.Id);

        var ratingStats = await _ratingLookup.GetServiceRatingStatsAsync([service.Id], cancellationToken);
        var (avgRating, reviewCount) = ratingStats.GetValueOrDefault(service.Id, (0.0, 0));

        return new ServiceResponse(
            service.Id,
            service.Name,
            service.Description,
            service.BasePrice,
            service.DeviceType,
            service.IsActive,
            service.ImageUrl,
            avgRating,
            reviewCount);
    }
}
