using MediatR;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Domain.Modules.Tickets.Events;

namespace RepairShop.Application.Modules.Tickets.EventHandlers;

internal sealed class TicketCreatedDomainEventBridgeHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<TicketCreatedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<TicketCreatedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return publisher.Publish(
            new TicketCreatedIntegrationEvent(e.TicketId, e.DeviceId, e.StatusCode, e.ReceivedAt),
            cancellationToken);
    }
}

internal sealed class TicketStatusChangedDomainEventBridgeHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<TicketStatusChangedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<TicketStatusChangedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return publisher.Publish(
            new TicketStatusChangedIntegrationEvent(
                e.TicketId, e.DeviceId, e.FromStatusCode, e.ToStatusCode, e.ChangedAt),
            cancellationToken);
    }
}
