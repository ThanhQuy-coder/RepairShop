using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Catalog.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Quotes;
using RepairShop.Application.Modules.Quotes.DTOs;
using RepairShop.Application.Modules.Tickets;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.Quotes;
using RepairShop.Domain.Modules.Quotes.Enums;

namespace RepairShop.Application.Modules.Quotes.Commands;

public class CreateQuoteCommandHandler : IRequestHandler<CreateQuoteCommand, QuoteResponse>
{
    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure("Items", message) });

    private readonly IRepairTicketRepository _ticketRepository;
    private readonly IQuoteRepository _quoteRepository;
    private readonly IRepairStatusRepository _statusRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly ICustomerLookupContract _customerRepository;
    private readonly IServiceCatalogContract _serviceCatalog;
    private readonly IInventoryReadContract _inventoryRead;
    private readonly INotificationService _notificationService;
    private readonly ILogger<CreateQuoteCommandHandler> _logger;

    public CreateQuoteCommandHandler(
        IRepairTicketRepository ticketRepository,
        IQuoteRepository quoteRepository,
        IRepairStatusRepository statusRepository,
        ICurrentUserService currentUser,
        ICustomerLookupContract customerRepository,
        IServiceCatalogContract serviceCatalog,
        IInventoryReadContract inventoryRead,
        INotificationService notificationService,
        ILogger<CreateQuoteCommandHandler> logger)
    {
        _ticketRepository = ticketRepository;
        _quoteRepository = quoteRepository;
        _statusRepository = statusRepository;
        _currentUser = currentUser;
        _customerRepository = customerRepository;
        _serviceCatalog = serviceCatalog;
        _inventoryRead = inventoryRead;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Thực hiện tạo mới 1 Quote cho RepairTicket, kèm các QuoteItem bên trong.
    /// Nếu là Requote (báo giá trước đó bị từ chối), sẽ đánh dấu Quote cũ là NeedsRequote.
    /// Nếu là Quote đầu tiên, sẽ chuyển RepairTicket sang trạng thái WaitingApproval.
    /// </summary>
    public async Task<QuoteResponse> Handle(CreateQuoteCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        var userId = _currentUser.UserId!.Value;

        var previous = ticket.Quotes.OrderByDescending(q => q.Version).FirstOrDefault();
        var isRequote = previous?.Status is QuoteStatus.QuoteRejected
            or QuoteStatus.NeedsRequote;

        if (isRequote)
            previous!.MarkNeedsRequote();

        var quote = new Quote(ticket.Id, request.Description, userId,
            (previous?.Version ?? 0) + 1, previous?.Id);

        var serviceIds = request.Items
            .Where(i => Enum.TryParse<QuoteItemType>(i.ItemType, true, out var t)
                && t == QuoteItemType.Service && i.ServiceId.HasValue && i.PartId is null)
            .Select(i => i.ServiceId!.Value)
            .Distinct()
            .ToList();

        var partIds = request.Items
            .Where(i => Enum.TryParse<QuoteItemType>(i.ItemType, true, out var t)
                && t == QuoteItemType.Part && i.PartId.HasValue && i.ServiceId is null)
            .Select(i => i.PartId!.Value)
            .Distinct()
            .ToList();

        var servicesById = serviceIds.Count > 0
            ? await _serviceCatalog.GetByIdsAsync(serviceIds, cancellationToken)
            : new Dictionary<Guid, ServiceCatalogItemDto>();

        var partsById = partIds.Count > 0
            ? await _inventoryRead.GetPartsByIdsAsync(partIds, cancellationToken)
            : new Dictionary<Guid, PartSummaryDto>();

        foreach (var item in request.Items)
        {
            if (!Enum.TryParse<QuoteItemType>(item.ItemType, true, out var itemType))
                throw Invalid("ItemType phải là Service hoặc Part.");

            if (itemType == QuoteItemType.Service)
            {
                if (item.ServiceId is null || item.PartId is not null)
                    throw Invalid("Hạng mục dịch vụ phải có ServiceId và không có PartId.");

                if (!servicesById.TryGetValue(item.ServiceId.Value, out var service) || service.IsDeleted)
                    throw new NotFoundException("Dịch vụ", item.ServiceId.Value);
                if (!service.IsActive)
                    throw Invalid($"Dịch vụ '{service.Name}' đã ngưng hoạt động.");
                if (!string.IsNullOrWhiteSpace(service.DeviceType) &&
                    !string.Equals(service.DeviceType, ticket.Device.DeviceType.ToString(), StringComparison.OrdinalIgnoreCase))
                    throw Invalid($"Dịch vụ '{service.Name}' không phù hợp với loại thiết bị.");
                if (service.BasePrice is null)
                    throw Invalid($"Dịch vụ '{service.Name}' chưa có giá niêm yết.");

                quote.AddItem(itemType, service.Name, item.Quantity, service.BasePrice.Value,
                    serviceId: service.Id);
            }
            else
            {
                if (item.PartId is null || item.ServiceId is not null)
                    throw Invalid("Hạng mục linh kiện phải có PartId và không có ServiceId.");

                if (!partsById.TryGetValue(item.PartId.Value, out var part) || part.IsDeleted)
                    throw new NotFoundException("Linh kiện", item.PartId.Value);
                if (!part.IsActive)
                    throw Invalid($"Linh kiện '{part.Name}' đã ngưng hoạt động.");

                quote.AddItem(itemType, part.Name, item.Quantity, part.UnitPrice, partId: part.Id);
            }
        }

        ticket.AttachQuote(quote);

        var waitingApprovalStatus = await _statusRepository.GetByCodeAsync(RepairStatusCodes.WaitingApproval);
        if (!isRequote)
        {
            ticket.SubmitQuote(waitingApprovalStatus, userId); // DIAGNOSING -> WAITING_APPROVAL
            _ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        }

        await _quoteRepository.AddAsync(quote);

        await _quoteRepository.SaveChangesAsync();

        await TicketNotificationHelper.NotifyCustomerIfLinkedAsync(
            _customerRepository, _notificationService, ticket.CustomerId,
            NotificationTypes.QuoteCreated, "Báo giá mới cần xác nhận",
            $"Phiếu {ticket.TicketCode} đã có báo giá {quote.TotalAmount:N0}đ, vui lòng xem và phản hồi.",
            ticket.Id);

        _logger.LogInformation("Tạo Quote {QuoteId} cho Ticket {TicketCode}, tổng tiền {TotalAmount}",
            quote.Id, ticket.TicketCode, quote.TotalAmount);

        return QuoteMapper.ToResponse(quote);
    }
}
