using RepairShop.Application.Modules.Reports.Queries;

namespace RepairShop.Application.Modules.Reports.Persistence;

internal interface IReportsQueryService
{
    Task<RepairSummary> GetRepairSummaryAsync();
    Task<RevenueSummary> GetRevenueSummaryAsync();
    Task<List<TechnicianSummaryItem>> GetTechnicianSummaryAsync();

    Task<RevenueReportResponse> GetRevenueReportAsync(DateTime? fromDate,
        DateTime? toDate, RevenueGroupBy groupBy);

    Task<List<TechnicianSummaryItem>> GetTechnicianPerformanceAsync(DateTime? fromDate, DateTime? toDate);
    Task<ProfitReportResponse> GetProfitReportAsync(DateTime? fromDate, DateTime? toDate);
    Task<List<StatusBreakdownItem>> GetStatusBreakdownAsync();
    Task<int> GetTotalCustomersAsync();
}
