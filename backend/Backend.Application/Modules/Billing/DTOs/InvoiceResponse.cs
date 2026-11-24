namespace RepairShop.Application.Modules.Billing.DTOs;

public record InvoiceResponse(Guid Id, Guid TicketId, decimal TotalAmount, string PaymentMethod, DateTime? PaidAt, DateTime CreatedAt);
