using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Warranty.DTOs;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Warranty.Queries;

internal sealed class GetWarrantyByTicketQueryHandler(
    ITicketLookupContract ticketLookup,
    IWarrantyRepository warrantyRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<GetWarrantyByTicketQuery, WarrantyResponse>
{
    public async Task<WarrantyResponse> Handle(
        GetWarrantyByTicketQuery request, CancellationToken cancellationToken)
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

        var warranty = await warrantyRepository.GetByTicketIdAsync(ticket.TicketId, cancellationToken)
            ?? throw new NotFoundException("Thông tin bảo hành của ticket", request.TicketId);

        return new WarrantyResponse(
            warranty.WarrantyCode, ticket.TicketId, warranty.StartDate, warranty.EndDate,
            warranty.Terms, warranty.Status.ToString(), warranty.IsExpired(), warranty.WarrantyPackageId);
    }
}
