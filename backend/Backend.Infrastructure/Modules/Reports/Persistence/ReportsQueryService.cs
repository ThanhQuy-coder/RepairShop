using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Reports.Persistence;
using RepairShop.Application.Modules.Reports.Queries;
using RepairShop.Domain.Common;
using RepairShop.Domain.Modules.Billing.Entities;
using RepairShop.Domain.Modules.Catalog.Entities;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Infrastructure.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Infrastructure.Modules.Reports.Persistence;

internal sealed class ReportsQueryService(IReadOnlyDbContext context) : IReportsQueryService
{
    private static readonly string[] PendingCodes =
        [RepairStatusCodes.CheckedIn, RepairStatusCodes.Assigned, RepairStatusCodes.Diagnosing,
         RepairStatusCodes.WaitingApproval, RepairStatusCodes.OnHold];
    private static readonly string[] InRepairCodes =
        [RepairStatusCodes.WaitingParts, RepairStatusCodes.InRepair, RepairStatusCodes.QaTesting,
         RepairStatusCodes.ReadyForPickup];

    public async Task<RepairSummary> GetRepairSummaryAsync()
    {
        var tickets = context.Set<RepairTicket>();
        var total = await tickets.CountAsync();
        var pending = await tickets.CountAsync(t => PendingCodes.Contains(t.Status.Code));
        var inRepair = await tickets.CountAsync(t => InRepairCodes.Contains(t.Status.Code));
        var completed = await tickets.CountAsync(t => t.Status.Code == RepairStatusCodes.Delivered);
        var cancelled = await tickets.CountAsync(t => t.Status.Code == RepairStatusCodes.ClosedRejected);

        return new RepairSummary(total, pending, inRepair, completed, cancelled);
    }

    public async Task<RevenueSummary> GetRevenueSummaryAsync()
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var weekStart = now.Date.AddDays(-(int)now.DayOfWeek + (now.DayOfWeek == DayOfWeek.Sunday ? -6 : 1));
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var paidInvoices = context.Set<Invoice>().Where(i => i.PaidAt != null);

        var today = await paidInvoices.Where(i => i.PaidAt >= todayStart).SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        var thisWeek = await paidInvoices.Where(i => i.PaidAt >= weekStart).SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        var thisMonth = await paidInvoices.Where(i => i.PaidAt >= monthStart).SumAsync(i => (decimal?)i.TotalAmount) ?? 0;

        return new RevenueSummary(today, thisWeek, thisMonth);
    }

    public Task<List<TechnicianSummaryItem>> GetTechnicianSummaryAsync() =>
        GetTechnicianPerformanceAsync(null, null);

    public async Task<RevenueReportResponse> GetRevenueReportAsync(DateTime? fromDate, DateTime? toDate, RevenueGroupBy groupBy)
    {
        var from = ToUtc(fromDate) ?? DateTime.UtcNow.AddDays(-30);
        var to = ToUtc(toDate) ?? DateTime.UtcNow;

        var invoicesInRange = await context.Set<Invoice>()
            .Where(i => i.CreatedAt >= from && i.CreatedAt <= to)
            .ToListAsync();

        var totalInvoices = invoicesInRange.Count;
        var paidInvoices = invoicesInRange.Where(i => i.PaidAt != null).ToList();
        var unpaidInvoices = totalInvoices - paidInvoices.Count;
        var totalRevenue = paidInvoices.Sum(i => i.TotalAmount);

        var grouped = groupBy == RevenueGroupBy.Day
            ? paidInvoices.GroupBy(i => i.PaidAt!.Value.Date.ToString("yyyy-MM-dd"))
            : paidInvoices.GroupBy(i => new DateTime(i.PaidAt!.Value.Year, i.PaidAt!.Value.Month, 1).ToString("yyyy-MM"));

        var items = grouped
            .Select(g => new RevenuePeriodItem(g.Key, g.Sum(i => i.TotalAmount), g.Count()))
            .OrderBy(i => i.Period)
            .ToList();

        return new RevenueReportResponse(items, totalRevenue, totalInvoices, paidInvoices.Count, unpaidInvoices);
    }

    public async Task<List<TechnicianSummaryItem>> GetTechnicianPerformanceAsync(
        DateTime? fromDate,
        DateTime? toDate)
    {
        var from = ToUtc(fromDate);
        var to = ToUtc(toDate);

        var technicians = await context.Set<User>()
            .Where(u => u.Role.Name == Roles.Technician && u.IsActive)
            .Select(u => new { u.Id, u.FullName })
            .ToListAsync();

        if (technicians.Count == 0)
            return [];

        var technicianIds = technicians.Select(t => t.Id).ToList();

        var deliveredQuery = context.Set<RepairTicket>()
            .Where(t =>
                t.TechnicianId.HasValue &&
                technicianIds.Contains(t.TechnicianId.Value) &&
                t.Status.Code == RepairStatusCodes.Delivered &&
                t.DeliveredAt != null);

        if (from.HasValue)
            deliveredQuery = deliveredQuery.Where(t => t.DeliveredAt >= from.Value);

        if (to.HasValue)
            deliveredQuery = deliveredQuery.Where(t => t.DeliveredAt <= to.Value);

        var deliveredStats = await deliveredQuery
            .GroupBy(t => t.TechnicianId)
            .Select(g => new
            {
                TechnicianId = g.Key!.Value,
                Completed = g.Count(),
                AverageHours = g.Average(t => (t.DeliveredAt!.Value - t.ReceivedAt).TotalHours)
            })
            .ToDictionaryAsync(x => x.TechnicianId);

        var inProgressStats = await context.Set<RepairTicket>()
            .Where(t =>
                t.TechnicianId.HasValue &&
                technicianIds.Contains(t.TechnicianId.Value) &&
                InRepairCodes.Contains(t.Status.Code))
            .GroupBy(t => t.TechnicianId)
            .Select(g => new
            {
                TechnicianId = g.Key!.Value,
                InProgress = g.Count()
            })
            .ToDictionaryAsync(x => x.TechnicianId);

        return technicians
            .Select(tech =>
            {
                deliveredStats.TryGetValue(tech.Id, out var delivered);
                inProgressStats.TryGetValue(tech.Id, out var inProgress);

                return new TechnicianSummaryItem(
                    tech.FullName,
                    delivered?.Completed ?? 0,
                    inProgress?.InProgress ?? 0,
                    delivered?.AverageHours);
            })
            .OrderByDescending(x => x.Completed)
            .ToList();
    }

    public async Task<ProfitReportResponse> GetProfitReportAsync(DateTime? fromDate, DateTime? toDate)
    {
        var from = ToUtc(fromDate) ?? DateTime.UtcNow.AddDays(-30);
        var toExclusive = ToUtc(toDate)?.Date.AddDays(1) ?? DateTime.UtcNow;

        var invoices = await context.Set<Invoice>()
            .Where(invoice => invoice.PaidAt != null &&
                invoice.PaidAt >= from && invoice.PaidAt < toExclusive)
            .ToListAsync();
        var ticketIds = invoices.Select(invoice => invoice.RepairTicketId).ToList();
        var tickets = await context.Set<RepairTicket>()
            .Where(ticket => ticketIds.Contains(ticket.Id))
            .Include(ticket => ticket.TicketParts)
            .ToDictionaryAsync(ticket => ticket.Id);

        var quoteIds = invoices
            .Where(invoice => invoice.QuoteId.HasValue)
            .Select(invoice => invoice.QuoteId!.Value)
            .Distinct()
            .ToList();
        var quotes = await context.Set<Quote>()
            .Where(quote => quoteIds.Contains(quote.Id))
            .Include(quote => quote.Items)
            .ToDictionaryAsync(quote => quote.Id);

        var serviceIds = quotes.Values
            .SelectMany(q => q.Items)
            .Where(item => item.ServiceId.HasValue)
            .Select(item => item.ServiceId!.Value)
            .Distinct()
            .ToList();
        var serviceNames = serviceIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await context.Set<Service>()
                .Where(s => serviceIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s.Name);

        var items = invoices.Select(invoice =>
        {
            var revenue = invoice.TotalAmount;
            var cost = tickets[invoice.RepairTicketId].TicketParts.Sum(part => part.CostSubtotal);
            var profit = revenue - cost;
            var margin = revenue == 0 ? 0 : profit / revenue * 100;
            return new ProfitReportItem(
                tickets[invoice.RepairTicketId].TicketCode, revenue, cost, profit, margin);
        }).ToList();

        var serviceRows = new List<(string Name, Guid? ServiceId, Guid TicketId, decimal Revenue)>();
        foreach (var invoice in invoices)
        {
            var serviceRevenue = quotes.TryGetValue(invoice.QuoteId ?? Guid.Empty, out var quote)
                ? quote.Items
                    .Where(item => item.ServiceId.HasValue)
                    .GroupBy(item => new
                    {
                        item.ServiceId,
                        Name = serviceNames.GetValueOrDefault(item.ServiceId!.Value) ?? item.Description
                    })
                    .Select(group => (Name: group.Key.Name, ServiceId: group.Key.ServiceId, Revenue: group.Sum(item => item.Subtotal)))
                    .ToList()
                : [];

            var totalServiceRevenue = serviceRevenue.Sum(row => row.Revenue);
            foreach (var row in serviceRevenue)
                serviceRows.Add((row.Name, row.ServiceId, invoice.RepairTicketId, row.Revenue));

            var otherRevenue = invoice.TotalAmount - totalServiceRevenue;
            if (otherRevenue > 0)
                serviceRows.Add(("Khác / linh kiện", null, invoice.RepairTicketId, otherRevenue));

            if (serviceRevenue.Count == 0 && otherRevenue <= 0)
                serviceRows.Add(("Chưa phân loại", null, invoice.RepairTicketId, invoice.TotalAmount));
        }

        var byService = serviceRows
            .GroupBy(row => row.Name)
            .Select(group =>
            {
                var revenue = group.Sum(row => row.Revenue);
                var groupCost = group
                    .GroupBy(row => row.TicketId)
                    .Sum(ticketRows =>
                    {
                        var ticketCost = tickets[ticketRows.Key].TicketParts.Sum(part => part.CostSubtotal);
                        var ticketRevenue = ticketRows.Sum(row => row.Revenue);
                        var invoiceRevenue = invoices
                            .Where(invoice => invoice.RepairTicketId == ticketRows.Key)
                            .Sum(invoice => invoice.TotalAmount);
                        return invoiceRevenue == 0 ? 0 : ticketCost * ticketRevenue / invoiceRevenue;
                    });
                var grossProfit = revenue - groupCost;
                return new ProfitByServiceItem(
                    group.Key,
                    group.Select(row => row.TicketId).Distinct().Count(),
                    revenue,
                    groupCost,
                    grossProfit,
                    revenue == 0 ? 0 : grossProfit / revenue * 100);
            })
            .OrderByDescending(item => item.GrossProfit)
            .ToList();

        var totalRevenue = items.Sum(item => item.Revenue);
        var totalCost = items.Sum(item => item.Cost);
        var grossProfit = items.Sum(item => item.GrossProfit);
        var marginPercent = totalRevenue == 0 ? 0 : grossProfit / totalRevenue * 100;
        return new ProfitReportResponse(items, totalRevenue, totalCost, grossProfit, marginPercent, byService);
    }

    private static DateTime? ToUtc(DateTime? value)
    {
        if (value is null) return null;

        return value.Value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
            : value.Value.ToUniversalTime();
    }

    private static readonly Dictionary<string, string> StatusLabels = new()
    {
        [RepairStatusCodes.CheckedIn] = "Đã tiếp nhận",
        [RepairStatusCodes.Assigned] = "Đã phân công",
        [RepairStatusCodes.Diagnosing] = "Đang chẩn đoán",
        [RepairStatusCodes.WaitingApproval] = "Chờ xác nhận",
        [RepairStatusCodes.OnHold] = "Tạm hoãn",
        [RepairStatusCodes.WaitingParts] = "Chờ linh kiện",
        [RepairStatusCodes.InRepair] = "Đang sửa chữa",
        [RepairStatusCodes.QaTesting] = "Đang kiểm thử",
        [RepairStatusCodes.ReadyForPickup] = "Sẵn sàng bàn giao",
        [RepairStatusCodes.Delivered] = "Đã hoàn thành",
        [RepairStatusCodes.ClosedRejected] = "Đã đóng",
    };

    public async Task<List<StatusBreakdownItem>> GetStatusBreakdownAsync()
    {
        var grouped = await context.Set<RepairTicket>()
            .GroupBy(t => t.Status.Code)
            .Select(g => new { StatusCode = g.Key, Count = g.Count() })
            .ToListAsync();

        return grouped
            .Select(g => new StatusBreakdownItem(g.StatusCode, StatusLabels.GetValueOrDefault(g.StatusCode, g.StatusCode), g.Count))
            .OrderByDescending(s => s.Count)
            .ToList();
    }

    public Task<int> GetTotalCustomersAsync() => context.Set<Customer>().CountAsync();
}
