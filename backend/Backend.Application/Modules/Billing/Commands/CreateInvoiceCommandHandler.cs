using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Billing.DTOs;
using RepairShop.Application.Modules.Billing.Persistence;
using RepairShop.Application.Modules.Quotes.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Billing.Entities;
using RepairShop.Domain.Modules.Billing.Enums;

namespace RepairShop.Application.Modules.Billing.Commands;

internal sealed class CreateInvoiceCommandHandler(
    ITicketLookupContract ticketLookup,
    IQuoteLookupContract quoteLookup,
    IInvoiceRepository invoiceRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateInvoiceCommand, InvoiceResponse>
{
    public async Task<InvoiceResponse> Handle(
        CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketLookup.GetAccessSummaryAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (ticket.StatusCode != RepairStatusCodes.ReadyForPickup)
            throw new DomainException("Chỉ xuất hóa đơn khi thiết bị đã sẵn sàng bàn giao (READY_FOR_PICKUP).");

        if (await invoiceRepository.ExistsByTicketIdAsync(ticket.TicketId, cancellationToken))
            throw new DomainException("Ticket này đã có hóa đơn.");

        var approvedQuote = await quoteLookup.GetApprovedByTicketIdAsync(ticket.TicketId, cancellationToken)
            ?? throw new DomainException("Ticket chưa có báo giá được duyệt, không thể xuất hóa đơn.");

        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, ignoreCase: true, out var paymentMethod))
            throw new DomainException($"Phương thức thanh toán '{request.PaymentMethod}' không hợp lệ.");

        var userId = currentUser.UserId!.Value;
        var invoice = new Invoice(
            ticket.TicketId,
            approvedQuote.QuoteId,
            approvedQuote.TotalAmount,
            paymentMethod,
            userId);

        await invoiceRepository.AddAsync(invoice, cancellationToken);
        await invoiceRepository.SaveChangesAsync();

        return new InvoiceResponse(
            invoice.Id,
            ticket.TicketId,
            invoice.TotalAmount,
            invoice.PaymentMethod.ToString(),
            invoice.PaidAt,
            invoice.CreatedAt);
    }
}
