using MediatR;
using RepairShop.Application.Common.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Commands;

namespace RepairShop.Application.Modules.Tickets.Queries;

public class GetTicketImagesQueryHandler : IRequestHandler<GetTicketImagesQuery, List<TicketImageResponse>>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly ICurrentUserService _currentUser;

    public GetTicketImagesQueryHandler(IRepairTicketRepository ticketRepository, ICurrentUserService currentUser)
    {
        _ticketRepository = ticketRepository;
        _currentUser = currentUser;
    }

    public async Task<List<TicketImageResponse>> Handle(GetTicketImagesQuery request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, _currentUser);

        return ticket.Images
            .Select(i => new TicketImageResponse(i.Id, i.ImageUrl, i.ImageType.ToString(), i.UploadedAt))
            .ToList();
    }
}
