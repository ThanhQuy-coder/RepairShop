using MediatR;
using RepairShop.Application.Modules.Reports.Persistence;

namespace RepairShop.Application.Modules.Reports.Queries;

internal sealed class GetProfitReportQueryHandler(IReportsQueryService reportsQueryService)
    : IRequestHandler<GetProfitReportQuery, ProfitReportResponse>
{
    public Task<ProfitReportResponse> Handle(
        GetProfitReportQuery request, CancellationToken cancellationToken)
        => reportsQueryService.GetProfitReportAsync(request.FromDate, request.ToDate);
}
