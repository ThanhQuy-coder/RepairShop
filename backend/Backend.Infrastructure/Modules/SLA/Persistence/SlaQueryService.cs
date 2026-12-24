using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Domain.Modules.SLA.Entities;
using RepairShop.Domain.Modules.SLA.Enums;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.SLA.Persistence;

internal sealed class SlaQueryService(IReadOnlyDbContext readOnlyDb) : ISlaQueryService
{
    public async Task<SlaSummaryResponse> GetSummaryAsync(
        Guid? technicianId, Guid? receptionistId, CancellationToken cancellationToken)
    {
        var query = from sla in readOnlyDb.Set<TicketSLA>()
                    join ticket in readOnlyDb.Set<RepairTicket>() on sla.RepairTicketId equals ticket.Id
                    where sla.Status != SLAStatus.Completed
                    select new { sla.Status, ticket.TechnicianId, ticket.ReceptionistId };

        if (technicianId is Guid techId)
            query = query.Where(x => x.TechnicianId == techId);
        else if (receptionistId is Guid recId)
            query = query.Where(x => x.ReceptionistId == recId);

        var counts = await query
            .GroupBy(x => x.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        int Count(SLAStatus status)
            => counts.FirstOrDefault(item => item.Status == status)?.Count ?? 0;

        return new SlaSummaryResponse(
            Count(SLAStatus.OnTrack),
            Count(SLAStatus.DueSoon),
            Count(SLAStatus.Overdue),
            counts.Sum(item => item.Count));
    }

    public async Task<SlaTicketListResponse> GetTicketsAsync(
        SLAStatus? slaStatus, string? statusCode, DeviceType? deviceType,
        Guid? technicianId, Guid? receptionistId,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = BuildJoinedQuery(includeCompleted: false);

        if (technicianId is Guid techId)
            query = query.Where(x => x.TicketTechnicianId == techId);
        else if (receptionistId is Guid recId)
            query = query.Where(x => x.TicketReceptionistId == recId);

        if (slaStatus is not null)
            query = query.Where(x => x.SlaStatus == slaStatus);
        if (!string.IsNullOrWhiteSpace(statusCode))
            query = query.Where(x => x.StatusCode == statusCode);
        if (deviceType is not null)
            query = query.Where(x => x.DeviceType == deviceType);

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.SlaStatus == SLAStatus.Overdue ? 0 : 1)
            .ThenBy(x => x.DueAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new SlaTicketItem(
                x.RepairTicketId,
                x.TicketCode,
                x.CustomerName,
                x.DeviceBrand + " " + x.DeviceModel,
                x.StatusCode,
                x.StatusLabel,
                x.TechnicianName,
                x.StartedAt,
                x.DueAt,
                x.SlaStatus,
                x.SlaStatus != SLAStatus.Completed))
            .ToListAsync(cancellationToken);

        return new SlaTicketListResponse(items, total);
    }

    public async Task<SlaAnalyticsResponse> GetAnalyticsAsync(
        CancellationToken cancellationToken)
    {
        var active = readOnlyDb.Set<TicketSLA>()
            .Where(sla => sla.Status != SLAStatus.Completed);

        var total = await active.CountAsync(cancellationToken);
        var onTrack = await active.CountAsync(sla => sla.Status == SLAStatus.OnTrack, cancellationToken);
        var dueSoon = await active.CountAsync(sla => sla.Status == SLAStatus.DueSoon, cancellationToken);
        var overdue = await active.CountAsync(sla => sla.Status == SLAStatus.Overdue, cancellationToken);

        var completed = readOnlyDb.Set<TicketSLA>()
            .Where(sla => sla.Status == SLAStatus.Completed);
        var completedOnTime = await completed.CountAsync(
            sla => sla.CompletedAt <= sla.DueAt, cancellationToken);
        var complianceTotal = total + await completed.CountAsync(cancellationToken);
        var complianceRate = complianceTotal == 0
            ? 100m
            : Math.Round((decimal)(onTrack + completedOnTime) * 100 / complianceTotal, 1);

        var stepRows = await (
            from sla in active
            join ticket in readOnlyDb.Set<RepairTicket>() on sla.RepairTicketId equals ticket.Id
            join status in readOnlyDb.Set<RepairStatus>() on ticket.StatusId equals status.Id
            group sla by new { sla.StatusCode, Label = status.Name, sla.Status } into g
            select new
            {
                g.Key.StatusCode,
                g.Key.Label,
                g.Key.Status,
                Count = g.Count()
            }).ToListAsync(cancellationToken);

        var byStep = stepRows
            .GroupBy(item => new { item.StatusCode, item.Label })
            .Select(group => new SlaStepSummary(
                group.Key.StatusCode,
                group.Key.Label,
                group.Sum(item => item.Count),
                group.Where(item => item.Status == SLAStatus.Overdue)
                    .Sum(item => item.Count)))
            .OrderByDescending(item => item.Overdue)
            .ToList();

        var technicianRows = await (
            from sla in readOnlyDb.Set<TicketSLA>()
            join ticket in readOnlyDb.Set<RepairTicket>() on sla.RepairTicketId equals ticket.Id
            where ticket.TechnicianId != null
            join tech in readOnlyDb.Set<User>() on ticket.TechnicianId equals tech.Id
            select new
            {
                TechnicianName = tech.FullName,
                sla.Status,
                IsCompletedOnTime = sla.CompletedAt != null && sla.CompletedAt <= sla.DueAt
            } into row
            group row by new { row.TechnicianName, row.Status, row.IsCompletedOnTime } into g
            select new
            {
                g.Key.TechnicianName,
                g.Key.Status,
                g.Key.IsCompletedOnTime,
                Count = g.Count()
            }).ToListAsync(cancellationToken);

        var byTechnician = technicianRows
            .GroupBy(item => item.TechnicianName)
            .Select(group =>
            {
                var groupTotal = group.Sum(item => item.Count);
                var onTime = group
                    .Where(item => item.Status == SLAStatus.OnTrack || item.IsCompletedOnTime)
                    .Sum(item => item.Count);
                return new SlaTechnicianSummary(
                    group.Key,
                    group.Where(item => item.Status != SLAStatus.Completed)
                        .Sum(item => item.Count),
                    group.Where(item => item.Status == SLAStatus.DueSoon)
                        .Sum(item => item.Count),
                    group.Where(item => item.Status == SLAStatus.Overdue)
                        .Sum(item => item.Count),
                    groupTotal == 0 ? 100m : Math.Round(onTime * 100m / groupTotal, 1));
            })
            .OrderByDescending(item => item.Overdue)
            .ToList();

        var deviceRows = await (
            from sla in active
            join ticket in readOnlyDb.Set<RepairTicket>() on sla.RepairTicketId equals ticket.Id
            join device in readOnlyDb.Set<Device>() on ticket.DeviceId equals device.Id
            group sla by new { device.DeviceType, sla.Status } into g
            select new
            {
                g.Key.DeviceType,
                g.Key.Status,
                Count = g.Count()
            }).ToListAsync(cancellationToken);

        var byDevice = deviceRows
            .GroupBy(item => item.DeviceType)
            .Select(group => new SlaDeviceSummary(
                group.Key.ToString(),
                group.Sum(item => item.Count),
                group.Where(item => item.Status == SLAStatus.Overdue)
                    .Sum(item => item.Count)))
            .OrderByDescending(item => item.Overdue)
            .ToList();

        return new SlaAnalyticsResponse(total, onTrack, dueSoon, overdue,
            complianceRate, byStep, byTechnician, byDevice);
    }

    public async Task<SlaMyTicketsResponse> GetMyTicketsAsync(
        Guid technicianId, CancellationToken cancellationToken)
    {
        var items = await BuildJoinedQuery(includeCompleted: false)
            .Where(x => x.TicketTechnicianId == technicianId)
            .OrderBy(x => x.SlaStatus == SLAStatus.Overdue ? 0 : 1)
            .ThenBy(x => x.DueAt)
            .Select(x => new SlaTicketItem(
                x.RepairTicketId,
                x.TicketCode,
                x.CustomerName,
                x.DeviceBrand + " " + x.DeviceModel,
                x.StatusCode,
                x.StatusLabel,
                x.TechnicianName,
                x.StartedAt,
                x.DueAt,
                x.SlaStatus,
                x.SlaStatus != SLAStatus.Completed))
            .ToListAsync(cancellationToken);

        var completed = await BuildJoinedQuery(includeCompleted: true)
            .Where(x => x.SlaStatus == SLAStatus.Completed && x.TicketTechnicianId == technicianId)
            .OrderByDescending(x => x.CompletedAt)
            .Take(20)
            .Select(x => new SlaCompletedItem(
                new SlaTicketItem(
                    x.RepairTicketId,
                    x.TicketCode,
                    x.CustomerName,
                    x.DeviceBrand + " " + x.DeviceModel,
                    x.StatusCode,
                    x.StatusLabel,
                    x.TechnicianName,
                    x.StartedAt,
                    x.DueAt,
                    x.SlaStatus,
                    false),
                x.CompletedAt <= x.DueAt))
            .ToListAsync(cancellationToken);

        return new SlaMyTicketsResponse(
            items.Count(item => item.SlaStatus == SLAStatus.Overdue),
            items.Count(item => item.SlaStatus == SLAStatus.DueSoon),
            items.Count(item => item.SlaStatus == SLAStatus.OnTrack),
            items,
            completed);
    }

    private IQueryable<JoinedSlaRow> BuildJoinedQuery(bool includeCompleted)
    {
        var slas = readOnlyDb.Set<TicketSLA>();
        if (!includeCompleted)
            slas = slas.Where(sla => sla.Status != SLAStatus.Completed);

        return from sla in slas
               join ticket in readOnlyDb.Set<RepairTicket>() on sla.RepairTicketId equals ticket.Id
               join customer in readOnlyDb.Set<Customer>() on ticket.CustomerId equals customer.Id
               join device in readOnlyDb.Set<Device>() on ticket.DeviceId equals device.Id
               join status in readOnlyDb.Set<RepairStatus>() on ticket.StatusId equals status.Id
               join techJoin in readOnlyDb.Set<User>() on ticket.TechnicianId equals techJoin.Id into techGroup
               from tech in techGroup.DefaultIfEmpty()
               select new JoinedSlaRow(
                   sla.RepairTicketId,
                   ticket.TicketCode,
                   customer.FullName,
                   device.Brand,
                   device.Model,
                   device.DeviceType,
                   sla.StatusCode,
                   status.Name,
                   ticket.TechnicianId,
                   ticket.ReceptionistId,
                   tech == null ? null : tech.FullName,
                   sla.StartedAt,
                   sla.DueAt,
                   sla.CompletedAt,
                   sla.Status);
    }

    private sealed record JoinedSlaRow(
        Guid RepairTicketId,
        string TicketCode,
        string CustomerName,
        string DeviceBrand,
        string DeviceModel,
        DeviceType DeviceType,
        string StatusCode,
        string StatusLabel,
        Guid? TicketTechnicianId,
        Guid TicketReceptionistId,
        string? TechnicianName,
        DateTime StartedAt,
        DateTime DueAt,
        DateTime? CompletedAt,
        SLAStatus SlaStatus);
}
