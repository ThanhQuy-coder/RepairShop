using MediatR;
using RepairShop.Application.Modules.Reports.Persistence;

namespace RepairShop.Application.Modules.Reports.Queries;

public record GetTechnicianPerformanceQuery(DateTime? FromDate, DateTime? ToDate)
    : IRequest<List<TechnicianSummaryItem>>;

internal sealed class GetTechnicianPerformanceQueryHandler(IReportsQueryService reportsQueryService)
    : IRequestHandler<GetTechnicianPerformanceQuery, List<TechnicianSummaryItem>>
{
    public Task<List<TechnicianSummaryItem>> Handle(GetTechnicianPerformanceQuery request, CancellationToken cancellationToken) =>
        reportsQueryService.GetTechnicianPerformanceAsync(request.FromDate, request.ToDate);
}
