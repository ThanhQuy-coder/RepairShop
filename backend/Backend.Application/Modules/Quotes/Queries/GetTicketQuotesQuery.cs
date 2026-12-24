using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Quotes.DTOs;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Quotes.Queries;

public record GetTicketQuotesQuery(Guid TicketId) : IRequest<List<QuoteResponse>>;

internal sealed class GetTicketQuotesQueryHandler(
    ITicketLookupContract ticketLookup,
    IQuoteRepository quoteRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTicketQuotesQuery, List<QuoteResponse>>
{
    public async Task<List<QuoteResponse>> Handle(GetTicketQuotesQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketLookup.GetAccessSummaryAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (currentUser.Role == Roles.Customer)
        {
            if (ticket.CustomerUserId is null || ticket.CustomerUserId != currentUser.UserId)
                throw new ForbiddenException("Bạn không có quyền truy cập phiếu sửa chữa này.");
        }
        else if (currentUser.Role == Roles.Technician && ticket.TechnicianId != currentUser.UserId)
        {
            throw new ForbiddenException("Bạn chỉ được thao tác trên phiếu sửa chữa đã được phân công cho mình.");
        }

        var quotes = await quoteRepository.GetByTicketIdAsync(ticket.TicketId, cancellationToken);
        return quotes.Select(QuoteMapper.ToResponse).ToList();
    }
}
