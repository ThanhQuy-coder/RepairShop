using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.SLA.Commands;

public sealed record RunSlaMonitoringCycleCommand(double DueSoonThresholdPercent = 20d) : IRequest<int>;

internal sealed class RunSlaMonitoringCycleCommandHandler(
    ITicketSlaRepository ticketSlaRepository,
    ITicketSlaInfoContract ticketSlaInfoContract,
    INotificationService notifications,
    ILogger<RunSlaMonitoringCycleCommandHandler> logger)
    : IRequestHandler<RunSlaMonitoringCycleCommand, int>
{
    public async Task<int> Handle(
        RunSlaMonitoringCycleCommand request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var records = await ticketSlaRepository.GetActiveBatchForMonitoringAsync(500, cancellationToken);
        var ticketInfos = records.Count == 0
            ? new Dictionary<Guid, TicketSlaBasicInfoDto>()
            : await ticketSlaInfoContract.GetBasicInfosByIdsAsync(
                records.Select(r => r.RepairTicketId).Distinct(), cancellationToken);

        foreach (var record in records)
        {
            try
            {
                var becameOverdue = now >= record.DueAt && record.MarkOverdue(now);
                if (!becameOverdue)
                {
                    record.RefreshStatus(now, request.DueSoonThresholdPercent);
                    continue;
                }

                if (!ticketInfos.TryGetValue(record.RepairTicketId, out var ticket))
                    continue;

                const string type = "SLA_OVERDUE";
                var title = $"Phiếu {ticket.TicketCode} đã quá hạn SLA";
                var message = $"Phiếu sửa chữa {ticket.TicketCode} đã vượt thời hạn xử lý SLA.";
                await notifications.CreateForRoleAsync(
                    Roles.Admin, type, title, message, "RepairTicket", ticket.TicketId);
                await notifications.CreateForRoleAsync(
                    Roles.Receptionist, type, title, message, "RepairTicket", ticket.TicketId);
                if (ticket.TechnicianId is Guid technicianId)
                    await notifications.CreateAsync(
                        technicianId, type, title, message, "RepairTicket", ticket.TicketId);
            }
            catch (Exception ex)
            {
                record.ReleaseOverdueNotification();
                logger.LogError(ex, "SLA record {SlaId} failed during monitoring.", record.Id);
            }
        }

        await ticketSlaRepository.SaveChangesAsync(cancellationToken);
        logger.LogInformation("SLA monitoring checked {Count} records.", records.Count);
        return records.Count;
    }
}
