namespace RepairShop.Application.Modules.Tickets.Contracts.Ports;

public sealed record TicketInvoiceDto(
    Guid Id,
    decimal TotalAmount,
    string PaymentMethod,
    DateTime? PaidAt,
    DateTime CreatedAt);

public interface ITicketInvoiceLookup
{
    Task<TicketInvoiceDto?> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
}
