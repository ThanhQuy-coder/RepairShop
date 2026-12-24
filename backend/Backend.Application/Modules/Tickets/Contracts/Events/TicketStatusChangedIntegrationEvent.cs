using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Tickets.Contracts.Events;

public sealed record TicketStatusChangedIntegrationEvent(
    Guid TicketId,
    Guid DeviceId,
    string FromStatusCode,
    string ToStatusCode,
    DateTime ChangedAt) : IIntegrationEvent;
