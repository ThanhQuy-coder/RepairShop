using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Quotes.Contracts.Events;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

internal sealed class PublicApproveQuoteCommandHandler(
    ITicketWorkflowContract ticketWorkflow,
    IQuoteRepository quoteRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    IPostCommitEventBuffer postCommitEvents,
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

            if (ticket.TechnicianId is Guid techId)
                postCommitEvents.Enqueue(new QuoteApprovedNotificationEvent(ticket.TicketId, ticket.TicketCode, techId));

            await quoteRepository.SaveChangesAsync();
            await ticketWorkflow.ApproveQuoteAsync(ticket.TicketId, actorUserId, note, cancellationToken);
        }, cancellationToken);

        logger.LogInformation(
            "Public tracking approve Quote {QuoteId} cho Ticket {TicketCode}, chuyển IN_REPAIR",
            quote.Id, ticket.TicketCode);

        return PublicQuoteActionHelper.ToPublicDto(quote);
    }
}
