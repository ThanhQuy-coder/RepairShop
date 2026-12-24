using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Tickets.Contracts.Events;

public sealed record TicketCreatedIntegrationEvent(
    Guid TicketId,
    Guid DeviceId,
    string StatusCode,
    DateTime ReceivedAt) : IIntegrationEvent;
