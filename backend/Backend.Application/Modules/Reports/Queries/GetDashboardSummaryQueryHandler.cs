using MediatR;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Reports.Persistence;

namespace RepairShop.Application.Modules.Reports.Queries;

internal sealed class GetDashboardSummaryQueryHandler(
    IReportsQueryService reportsQueryService,
    IInventoryReadContract inventoryRead)
    : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryResponse>
{
    public async Task<DashboardSummaryResponse> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var repair = await reportsQueryService.GetRepairSummaryAsync();
        var revenue = await reportsQueryService.GetRevenueSummaryAsync();
        var technicians = await reportsQueryService.GetTechnicianSummaryAsync();
        var statusBreakdown = await reportsQueryService.GetStatusBreakdownAsync();
        var totalCustomers = await reportsQueryService.GetTotalCustomersAsync();

        var inventoryStats = await inventoryRead.GetDashboardStatsAsync(cancellationToken);
        var inventory = new InventorySummary(
            inventoryStats.TotalParts, inventoryStats.LowStockCount,
            inventoryStats.OutOfStockCount);

        return new DashboardSummaryResponse(repair, revenue, technicians,
            inventory, statusBreakdown, totalCustomers);
    }
}
