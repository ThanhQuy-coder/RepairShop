using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

internal sealed class PublicRejectQuoteCommandHandler(
    ITicketWorkflowContract ticketWorkflow,
    IQuoteRepository quoteRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    ILogger<PublicRejectQuoteCommandHandler> logger)
    : IRequestHandler<PublicRejectQuoteCommand, PublicQuoteDto>
{
    public async Task<PublicQuoteDto> Handle(PublicRejectQuoteCommand request, CancellationToken cancellationToken)
    {
        var ticketCode = request.TicketCode.Trim().ToUpperInvariant();
        var ticket = await ticketWorkflow.GetQuoteWorkflowContextByCodeAsync(ticketCode, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketCode);

        PublicQuoteActionHelper.EnsureCanRespond(ticket, currentUser, request.Phone);
        var quotes = await quoteRepository.GetByTicketIdAsync(ticket.TicketId, cancellationToken);
        var quote = PublicQuoteActionHelper.FindLatestActionableQuote(ticket, quotes, request.QuoteId);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Reject(request.RejectReason.Trim());
            await quoteRepository.SaveChangesAsync();
        }, cancellationToken);

        logger.LogInformation(
            "Public tracking reject Quote {QuoteId} cho Ticket {TicketCode}, sẵn sàng cho NEEDS_REQUOTE",
            quote.Id, ticket.TicketCode);

        return PublicQuoteActionHelper.ToPublicDto(quote);
    }
}
