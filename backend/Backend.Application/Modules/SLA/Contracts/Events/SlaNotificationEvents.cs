using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.SLA.Contracts.Events;

public sealed record SlaOverdueNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid? TechnicianUserId) : IIntegrationEvent;
