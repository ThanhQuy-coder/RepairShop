using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Queries;

internal sealed class GetTicketImagesQueryHandler(
    IRepairTicketRepository ticketRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTicketImagesQuery, List<TicketImageResponse>>
{
    public async Task<List<TicketImageResponse>> Handle(GetTicketImagesQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        return ticket.Images
            .Select(i => new TicketImageResponse(i.Id, i.ImageUrl, i.ImageType.ToString(), i.UploadedAt))
            .ToList();
    }
}
