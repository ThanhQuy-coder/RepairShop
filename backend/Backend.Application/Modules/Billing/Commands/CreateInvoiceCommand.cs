using MediatR;
using RepairShop.Application.Modules.Billing.DTOs;

namespace RepairShop.Application.Modules.Billing.Commands;

public record CreateInvoiceCommand(Guid TicketId, string PaymentMethod) : IRequest<InvoiceResponse>;
