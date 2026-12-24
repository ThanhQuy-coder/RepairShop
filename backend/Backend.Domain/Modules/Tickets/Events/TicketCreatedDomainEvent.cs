using RepairShop.Domain.Common;

namespace RepairShop.Domain.Modules.Tickets.Events;

public sealed record TicketCreatedDomainEvent(
    Guid TicketId,
    Guid DeviceId,
    string StatusCode,
    DateTime ReceivedAt) : IDomainEvent
{
    public DateTime OccurredAtUtc => ReceivedAt;
}
