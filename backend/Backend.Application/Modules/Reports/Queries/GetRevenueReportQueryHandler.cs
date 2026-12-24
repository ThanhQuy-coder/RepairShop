using MediatR;
using RepairShop.Application.Modules.Reports.Persistence;

namespace RepairShop.Application.Modules.Reports.Queries;

internal sealed class GetRevenueReportQueryHandler(IReportsQueryService reportsQueryService)
    : IRequestHandler<GetRevenueReportQuery, RevenueReportResponse>
{
    public Task<RevenueReportResponse> Handle(GetRevenueReportQuery request, CancellationToken cancellationToken) =>
        reportsQueryService.GetRevenueReportAsync(request.FromDate, request.ToDate, request.GroupBy);
}
