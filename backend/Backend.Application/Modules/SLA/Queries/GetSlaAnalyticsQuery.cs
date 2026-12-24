using MediatR;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;

namespace RepairShop.Application.Modules.SLA.Queries;

public sealed record GetSlaAnalyticsQuery : IRequest<SlaAnalyticsResponse>;

internal sealed class GetSlaAnalyticsQueryHandler(ISlaQueryService queryService)
    : IRequestHandler<GetSlaAnalyticsQuery, SlaAnalyticsResponse>
{
    public Task<SlaAnalyticsResponse> Handle(
        GetSlaAnalyticsQuery request, CancellationToken cancellationToken)
        => queryService.GetAnalyticsAsync(cancellationToken);
}
