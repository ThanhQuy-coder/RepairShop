using MediatR;
using RepairShop.Application.Modules.Billing.DTOs;

namespace RepairShop.Application.Modules.Billing.Commands;

public record MarkInvoicePaidCommand(Guid InvoiceId, DateTime? PaidAt) : IRequest<InvoiceResponse>;
