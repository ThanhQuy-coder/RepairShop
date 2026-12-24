using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class AssignTechnicianCommandHandler(
    IRepairTicketRepository ticketRepository,
    IUserLookupContract userLookup,
    IRepairStatusRepository statusRepository,
    ICurrentUserService currentUser,
    INotificationService notificationService,
    ILogger<AssignTechnicianCommandHandler> logger)
    : IRequestHandler<AssignTechnicianCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(AssignTechnicianCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        var technician = await userLookup.GetByIdAsync(request.TechnicianId, cancellationToken)
            ?? throw new NotFoundException("Kỹ thuật viên", request.TechnicianId);

        if (technician.RoleName != Roles.Technician)
            throw new DomainException(
                $"User '{technician.FullName}' không có vai trò Technician, không thể phân công sửa chữa.");

        if (!technician.IsActive)
            throw new DomainException($"Kỹ thuật viên '{technician.FullName}' hiện đã bị khóa tài khoản.");

        var assignedStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.Assigned);

        var assignerId = currentUser.UserId
            ?? throw new UnauthorizedAccessException("Không xác định được người thực hiện thao tác từ token.");

        ticket.AssignTechnician(technician.Id, assignedStatus, assignerId, request.Note);

        var newHistory = ticket.StatusHistories.Last();
        ticketRepository.TrackNewStatusHistory(newHistory);

        await ticketRepository.SaveChangesAsync();

        await notificationService.CreateAsync(
            technician.Id, NotificationTypes.TicketAssigned, "Bạn được phân công phiếu mới",
            $"Phiếu {ticket.TicketCode} vừa được phân công cho bạn.", "Ticket", ticket.Id);

        logger.LogInformation("Gán Technician {TechnicianId} cho Ticket {TicketCode}",
            technician.Id, ticket.TicketCode);

        return TicketMapper.ToResponse(ticket);
    }
}
