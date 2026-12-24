using RepairShop.Domain.Common;

namespace RepairShop.Domain.Modules.Tickets.Events;

public sealed record TicketStatusChangedDomainEvent(
    Guid TicketId,
    Guid DeviceId,
    string FromStatusCode,
    string ToStatusCode,
    DateTime ChangedAt) : IDomainEvent
{
    public DateTime OccurredAtUtc => ChangedAt;
}
