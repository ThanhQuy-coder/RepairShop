using RepairShop.Application.Modules.Billing.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;

namespace RepairShop.Application.Modules.Billing.Services;

internal sealed class TicketInvoiceLookupService(IInvoiceRepository invoiceRepository)
    : ITicketInvoiceLookup
{
    public async Task<TicketInvoiceDto?> GetByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var invoice = await invoiceRepository.GetByTicketIdAsync(ticketId, cancellationToken);
        return invoice is null
            ? null
            : new TicketInvoiceDto(
                invoice.Id,
                invoice.TotalAmount,
                invoice.PaymentMethod.ToString(),
                invoice.PaidAt,
                invoice.CreatedAt);
    }
}
