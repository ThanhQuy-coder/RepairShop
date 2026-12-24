using MediatR;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Domain.Modules.SLA.Entities;

namespace RepairShop.Application.Modules.SLA.EventHandlers;

/// <summary>
/// Đồng bộ vòng đời TicketSLA khi có sự kiện tạo mới / đổi trạng thái phiếu sửa chữa (Pre-Commit).
/// Chạy trong cùng AppDbContext.SaveChangesAsync() nên không gọi lại SaveChangesAsync().
/// </summary>
internal sealed class TicketSlaSyncEventHandler(
    IDeviceLookupContract deviceLookup,
    ISlaPolicyRepository slaPolicyRepository,
    ITicketSlaRepository ticketSlaRepository)
    : INotificationHandler<TicketCreatedIntegrationEvent>,
      INotificationHandler<TicketStatusChangedIntegrationEvent>
{
    public async Task Handle(TicketCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var device = await deviceLookup.GetByIdAsync(notification.DeviceId, cancellationToken);
        if (device is null)
            return;

        var policy = await slaPolicyRepository.FindBestMatchingActiveAsync(
            notification.StatusCode, device.DeviceType, cancellationToken);

        if (policy is not null)
        {
            await ticketSlaRepository.AddAsync(
                new TicketSLA(
                    notification.TicketId,
                    policy.Id,
                    notification.StatusCode,
                    notification.ReceivedAt,
                    policy.DurationMinutes),
                cancellationToken);
        }
    }

    public async Task Handle(TicketStatusChangedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var activeSlas = await ticketSlaRepository.GetActiveByTicketIdAsync(
            notification.TicketId, cancellationToken);

        foreach (var activeSla in activeSlas)
        {
            activeSla.Complete(notification.ChangedAt);
        }

        var device = await deviceLookup.GetByIdAsync(notification.DeviceId, cancellationToken);
        if (device is null)
            return;

        var policy = await slaPolicyRepository.FindBestMatchingActiveAsync(
            notification.ToStatusCode, device.DeviceType, cancellationToken);

        if (policy is not null)
        {
            await ticketSlaRepository.AddAsync(
                new TicketSLA(
                    notification.TicketId,
                    policy.Id,
                    notification.ToStatusCode,
                    notification.ChangedAt,
                    policy.DurationMinutes),
                cancellationToken);
        }
    }
}
