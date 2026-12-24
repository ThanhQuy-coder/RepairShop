using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

internal sealed class PublicApproveQuoteCommandHandler(
    ITicketWorkflowContract ticketWorkflow,
    IQuoteRepository quoteRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    INotificationService notificationService,
    ILogger<PublicApproveQuoteCommandHandler> logger)
    : IRequestHandler<PublicApproveQuoteCommand, PublicQuoteDto>
{
    public async Task<PublicQuoteDto> Handle(PublicApproveQuoteCommand request, CancellationToken cancellationToken)
    {
        var ticketCode = request.TicketCode.Trim().ToUpperInvariant();
        var ticket = await ticketWorkflow.GetQuoteWorkflowContextByCodeAsync(ticketCode, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketCode);

        PublicQuoteActionHelper.EnsureCanRespond(ticket, currentUser, request.Phone);
        var quotes = await quoteRepository.GetByTicketIdAsync(ticket.TicketId, cancellationToken);
        var quote = PublicQuoteActionHelper.FindLatestActionableQuote(ticket, quotes, request.QuoteId);

        Guid actorUserId;
        string note;
        if (currentUser.UserId is Guid currentUserId && ticket.CustomerUserId == currentUserId)
        {
            actorUserId = currentUserId;
            note = "Khách hàng đồng ý báo giá qua trang tra cứu tiến độ";
        }
        else if (ticket.CustomerUserId is Guid linkedUserId)
        {
            actorUserId = linkedUserId;
            note = "Khách hàng đồng ý báo giá qua trang tra cứu tiến độ (xác thực SĐT)";
        }
        else
        {
            actorUserId = ticket.ReceptionistId;
            note = "Khách vãng lai đồng ý báo giá qua trang tra cứu tiến độ (xác thực SĐT)";
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Approve();
            await quoteRepository.SaveChangesAsync();
            await ticketWorkflow.ApproveQuoteAsync(ticket.TicketId, actorUserId, note, cancellationToken);
        }, cancellationToken);

        logger.LogInformation(
            "Public tracking approve Quote {QuoteId} cho Ticket {TicketCode}, chuyển IN_REPAIR",
            quote.Id, ticket.TicketCode);

        if (ticket.TechnicianId is not null)
        {
            await notificationService.CreateAsync(
                ticket.TechnicianId.Value,
                NotificationTypes.QuoteApproved,
                "Khách hàng đã chấp nhận báo giá",
                $"Phiếu {ticket.TicketCode} đã được khách hàng chấp nhận, bạn có thể bắt đầu sửa chữa.",
                "Ticket",
                ticket.TicketId);
        }

        return PublicQuoteActionHelper.ToPublicDto(quote);
    }
}
