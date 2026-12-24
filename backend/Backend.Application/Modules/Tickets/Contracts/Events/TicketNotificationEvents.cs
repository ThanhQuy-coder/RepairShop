using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Tickets.Contracts.Events;

public sealed record TicketAssignedNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid TechnicianUserId) : IIntegrationEvent;

public sealed record TicketDiagnosisSubmittedNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid ReceptionistUserId) : IIntegrationEvent;

public sealed record TicketReadyForPickupNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid CustomerUserId) : IIntegrationEvent;

public sealed record TicketDeliveredNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid CustomerUserId) : IIntegrationEvent;
