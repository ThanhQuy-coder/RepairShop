using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Quotes.Commands;

public class PublicApproveQuoteCommandHandler : IRequestHandler<PublicApproveQuoteCommand, PublicQuoteDto>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly IRepairStatusRepository _statusRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly ILogger<PublicApproveQuoteCommandHandler> _logger;

    public PublicApproveQuoteCommandHandler(
        IRepairTicketRepository ticketRepository,
        IRepairStatusRepository statusRepository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        ILogger<PublicApproveQuoteCommandHandler> logger)
    {
        _ticketRepository = ticketRepository;
        _statusRepository = statusRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<PublicQuoteDto> Handle(PublicApproveQuoteCommand request, CancellationToken cancellationToken)
    {
        var ticketCode = request.TicketCode.Trim().ToUpperInvariant();
        var ticket = await _ticketRepository.GetByTicketCodeForQuoteActionAsync(ticketCode)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketCode);

        PublicQuoteActionHelper.EnsureCanRespond(ticket, _currentUser, request.Phone);
        var quote = PublicQuoteActionHelper.FindLatestActionableQuote(ticket, request.QuoteId);

        Guid actorUserId;
        string note;
        if (_currentUser.UserId is Guid currentUserId && ticket.Customer.UserId == currentUserId)
        {
            actorUserId = currentUserId;
            note = "Khách hàng đồng ý báo giá qua trang tra cứu tiến độ";
        }
        else if (ticket.Customer.UserId is Guid linkedUserId)
        {
            actorUserId = linkedUserId;
            note = "Khách hàng đồng ý báo giá qua trang tra cứu tiến độ (xác thực SĐT)";
        }
        else
        {
            actorUserId = ticket.ReceptionistId;
            note = "Khách vãng lai đồng ý báo giá qua trang tra cứu tiến độ (xác thực SĐT)";
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Approve();

            var inRepairStatus = await _statusRepository.GetByCodeAsync(RepairStatusCodes.InRepair);
            ticket.ApproveQuote(inRepairStatus, actorUserId, note);

            _ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
            await _ticketRepository.SaveChangesAsync();
        }, cancellationToken);

        _logger.LogInformation(
            "Public tracking approve Quote {QuoteId} cho Ticket {TicketCode}, chuyển IN_REPAIR",
            quote.Id, ticket.TicketCode);

        if (ticket.TechnicianId is not null)
        {
            await _notificationService.CreateAsync(
                ticket.TechnicianId.Value,
                NotificationTypes.QuoteApproved,
                "Khách hàng đã chấp nhận báo giá",
                $"Phiếu {ticket.TicketCode} đã được khách hàng chấp nhận, bạn có thể bắt đầu sửa chữa.",
                "Ticket",
                ticket.Id);
        }

        return PublicQuoteActionHelper.ToPublicDto(quote);
    }
}
