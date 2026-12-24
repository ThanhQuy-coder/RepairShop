using RepairShop.Application.Common.Events;

namespace RepairShop.Application.Modules.Quotes.Contracts.Events;

public sealed record QuoteCreatedNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid CustomerUserId,
    decimal TotalAmount) : IIntegrationEvent;

public sealed record QuoteApprovedNotificationEvent(
    Guid TicketId,
    string TicketCode,
    Guid TechnicianUserId) : IIntegrationEvent;
