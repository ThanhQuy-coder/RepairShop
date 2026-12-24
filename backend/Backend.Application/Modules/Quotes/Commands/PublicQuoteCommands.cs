using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Quotes.Entities;

namespace RepairShop.Application.Modules.Quotes.Commands;

public record PublicApproveQuoteCommand(string TicketCode, Guid QuoteId, string? Phone) : IRequest<PublicQuoteDto>;

public record PublicRejectQuoteCommand(string TicketCode, Guid QuoteId, string? Phone, string RejectReason)
    : IRequest<PublicQuoteDto>;

internal static class PublicQuoteActionHelper
{
    public static string NormalizePhone(string? phone) =>
        new((phone ?? string.Empty).Where(char.IsDigit).ToArray());

    public static void EnsureCanRespond(
        TicketQuoteWorkflowContextDto ticket, ICurrentUserService currentUser, string? phone)
    {
        if (currentUser.UserId is Guid currentUserId && ticket.CustomerUserId == currentUserId)
            return;

        if (string.IsNullOrWhiteSpace(phone))
            throw new ForbiddenException("Vui lòng nhập số điện thoại đã đăng ký trên phiếu để xác nhận báo giá.");

        var normalizedInput = NormalizePhone(phone);
        var normalizedCustomerPhone = NormalizePhone(ticket.CustomerPhone);

        if (string.IsNullOrEmpty(normalizedInput) ||
            !string.Equals(normalizedInput, normalizedCustomerPhone, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Số điện thoại xác nhận không khớp với phiếu sửa chữa.");
        }
    }

    public static Quote FindLatestActionableQuote(
        TicketQuoteWorkflowContextDto ticket, IReadOnlyCollection<Quote> quotes, Guid quoteId)
    {
        if (ticket.StatusCode != RepairStatusCodes.WaitingApproval)
            throw new DomainException("Phiếu sửa chữa hiện không ở trạng thái chờ xác nhận báo giá.");

        var quote = quotes.FirstOrDefault(q => q.Id == quoteId)
            ?? throw new NotFoundException("Báo giá", quoteId);

        var latest = quotes
            .OrderByDescending(q => q.Version)
            .ThenByDescending(q => q.CreatedAt)
            .First();

        if (latest.Id != quote.Id)
            throw new DomainException("Chỉ có thể phản hồi phiên bản báo giá mới nhất.");

        return quote;
    }

    public static PublicQuoteDto ToPublicDto(Quote quote) => new(
        quote.Id,
        quote.Description,
        quote.TotalAmount,
        quote.Status.ToString(),
        quote.Version,
        quote.CreatedAt,
        quote.RejectReason,
        quote.Items
            .Select(i => new PublicQuoteItemDto(
                i.Id,
                i.ItemType.ToString(),
                i.Description,
                i.Quantity,
                i.UnitPrice,
                i.Subtotal))
            .ToList());
}
