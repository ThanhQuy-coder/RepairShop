using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Domain.Common;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public class PassQualityCheckCommandHandler : IRequestHandler<PassQualityCheckCommand, TicketResponse>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly IRepairStatusRepository _statusRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly ICustomerLookupContract _customerRepository;
    private readonly INotificationService _notificationService;
    private readonly ILogger<PassQualityCheckCommandHandler> _logger;
    private readonly ITicketInspectionGate _inspectionGate;

    public PassQualityCheckCommandHandler(
        IRepairTicketRepository ticketRepository,
        IRepairStatusRepository statusRepository,
        ICurrentUserService currentUser,
        ICustomerLookupContract customerRepository,
        INotificationService notificationService,
        ILogger<PassQualityCheckCommandHandler> logger,
        ITicketInspectionGate inspectionGate)
    {
        _ticketRepository = ticketRepository;
        _statusRepository = statusRepository;
        _currentUser = currentUser;
        _customerRepository = customerRepository;
        _notificationService = notificationService;
        _logger = logger;
        _inspectionGate = inspectionGate;
    }

    public async Task<TicketResponse> Handle(PassQualityCheckCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, _currentUser);

        var userId = _currentUser.UserId!.Value;

        await _inspectionGate.EnsureInspectionsCompleteAsync(ticket.Id, cancellationToken);

        var qaSummary =
            $"[QA - Chức năng] {request.FunctionalCheckNotes}\n" +
            $"[QA - Ngoại hình] {request.CosmeticCheckNotes}\n" +
            $"[QA - Lỗi ban đầu] {request.OriginalIssueResolvedNotes}";
        ticket.AddNote(qaSummary);

        var readyStatus = await _statusRepository.GetByCodeAsync(RepairStatusCodes.ReadyForPickup);

        ticket.PassQualityCheck(readyStatus, userId, "QA đạt — thiết bị sẵn sàng bàn giao");

        _ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await _ticketRepository.SaveChangesAsync();

        await TicketNotificationHelper.NotifyCustomerIfLinkedAsync(
            _customerRepository, _notificationService, ticket.CustomerId,
            NotificationTypes.TicketReadyForPickup, "Thiết bị đã sẵn sàng bàn giao",
            $"Phiếu {ticket.TicketCode} đã kiểm thử xong, mời bạn đến cửa hàng nhận máy.", ticket.Id);

        _logger.LogInformation("Ticket {TicketCode} QA ĐẠT, chuyển READY_FOR_PICKUP", ticket.TicketCode);

        return TicketMapper.ToResponse(ticket);
    }
}
