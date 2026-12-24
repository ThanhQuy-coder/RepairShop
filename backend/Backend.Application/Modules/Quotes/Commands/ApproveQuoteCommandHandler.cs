using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Quotes.Contracts.Events;
using RepairShop.Application.Modules.Quotes.DTOs;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;

namespace RepairShop.Application.Modules.Quotes.Commands;

internal sealed class ApproveQuoteCommandHandler(
    IQuoteRepository quoteRepository,
    ICustomerLookupContract customerLookup,
    ITicketWorkflowContract ticketWorkflow,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    IPostCommitEventBuffer postCommitEvents,
    ILogger<ApproveQuoteCommandHandler> logger)
    : IRequestHandler<ApproveQuoteCommand, QuoteResponse>
{
    public async Task<QuoteResponse> Handle(ApproveQuoteCommand request, CancellationToken cancellationToken)
    {
        var quote = await quoteRepository.GetByIdAsync(request.QuoteId)
            ?? throw new NotFoundException("Báo giá", request.QuoteId);

        var ticket = await ticketWorkflow.GetQuoteWorkflowContextAsync(quote.RepairTicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", quote.RepairTicketId);

        var customer = await customerLookup.GetByUserIdAsync(currentUser.UserId!.Value, cancellationToken);
        if (customer is null || ticket.CustomerId != customer.Id)
            throw new ForbiddenException("Bạn chỉ được phản hồi báo giá thuộc về chính mình.");

        var userId = currentUser.UserId!.Value;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Approve();

            if (ticket.TechnicianId is Guid techId)
                postCommitEvents.Enqueue(new QuoteApprovedNotificationEvent(ticket.TicketId, ticket.TicketCode, techId));

            await quoteRepository.SaveChangesAsync();
            await ticketWorkflow.ApproveQuoteAsync(ticket.TicketId, userId, null, cancellationToken);
        }, cancellationToken);

        logger.LogInformation("Quote {QuoteId} được duyệt, Ticket {TicketCode} chuyển IN_REPAIR",
            quote.Id, ticket.TicketCode);

        return QuoteMapper.ToResponse(quote);
    }
}
