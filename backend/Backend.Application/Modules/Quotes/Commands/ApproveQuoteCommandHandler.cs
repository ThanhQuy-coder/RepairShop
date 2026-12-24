using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Notifications.Contracts;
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
    INotificationService notificationService,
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
            await quoteRepository.SaveChangesAsync();
            await ticketWorkflow.ApproveQuoteAsync(ticket.TicketId, userId, null, cancellationToken);
        }, cancellationToken);

        logger.LogInformation("Quote {QuoteId} được duyệt, Ticket {TicketCode} chuyển IN_REPAIR",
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

        return QuoteMapper.ToResponse(quote);
    }
}
