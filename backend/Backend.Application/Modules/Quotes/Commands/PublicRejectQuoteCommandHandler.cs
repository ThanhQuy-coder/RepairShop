using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

public class PublicRejectQuoteCommandHandler : IRequestHandler<PublicRejectQuoteCommand, PublicQuoteDto>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PublicRejectQuoteCommandHandler> _logger;

    public PublicRejectQuoteCommandHandler(
        IRepairTicketRepository ticketRepository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        ILogger<PublicRejectQuoteCommandHandler> logger)
    {
        _ticketRepository = ticketRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PublicQuoteDto> Handle(PublicRejectQuoteCommand request, CancellationToken cancellationToken)
    {
        var ticketCode = request.TicketCode.Trim().ToUpperInvariant();
        var ticket = await _ticketRepository.GetByTicketCodeForQuoteActionAsync(ticketCode)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketCode);

        PublicQuoteActionHelper.EnsureCanRespond(ticket, _currentUser, request.Phone);
        var quote = PublicQuoteActionHelper.FindLatestActionableQuote(ticket, request.QuoteId);

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Reject(request.RejectReason.Trim());
            await _ticketRepository.SaveChangesAsync();
        }, cancellationToken);

        _logger.LogInformation(
            "Public tracking reject Quote {QuoteId} cho Ticket {TicketCode}, sẵn sàng cho NEEDS_REQUOTE",
            quote.Id, ticket.TicketCode);

        return PublicQuoteActionHelper.ToPublicDto(quote);
    }
}
