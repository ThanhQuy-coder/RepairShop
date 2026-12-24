using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Quotes.DTOs;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;

namespace RepairShop.Application.Modules.Quotes.Commands;

internal sealed class RejectQuoteCommandHandler(
    IQuoteRepository quoteRepository,
    ICustomerLookupContract customerLookup,
    ITicketWorkflowContract ticketWorkflow,
    ICurrentUserService currentUser,
    ILogger<RejectQuoteCommandHandler> logger,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RejectQuoteCommand, QuoteResponse>
{
    public async Task<QuoteResponse> Handle(RejectQuoteCommand request, CancellationToken cancellationToken)
    {
        var quote = await quoteRepository.GetByIdAsync(request.QuoteId)
            ?? throw new NotFoundException("Báo giá", request.QuoteId);

        var ticket = await ticketWorkflow.GetQuoteWorkflowContextAsync(quote.RepairTicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", quote.RepairTicketId);

        var customer = await customerLookup.GetByUserIdAsync(currentUser.UserId!.Value, cancellationToken);
        if (customer is null || ticket.CustomerId != customer.Id)
            throw new ForbiddenException("Bạn chỉ được phản hồi báo giá thuộc về chính mình.");

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Reject(request.RejectReason);
            await quoteRepository.SaveChangesAsync();
        }, cancellationToken);

        logger.LogInformation("Quote {QuoteId} bị từ chối, Ticket {TicketCode} sẵn sàng cho NEEDS_REQUOTE",
            quote.Id, ticket.TicketCode);

        return QuoteMapper.ToResponse(quote);
    }
}
