using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Catalog.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Quotes.DTOs;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Quotes.Enums;

namespace RepairShop.Application.Modules.Quotes.Commands;

internal sealed class CreateQuoteCommandHandler(
    ITicketWorkflowContract ticketWorkflow,
    IQuoteRepository quoteRepository,
    ICurrentUserService currentUser,
    ICustomerLookupContract customerLookup,
    IServiceCatalogContract serviceCatalog,
    IInventoryReadContract inventoryRead,
    INotificationService notificationService,
    IUnitOfWork unitOfWork,
    ILogger<CreateQuoteCommandHandler> logger)
    : IRequestHandler<CreateQuoteCommand, QuoteResponse>
{
    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure("Items", message) });

    public async Task<QuoteResponse> Handle(CreateQuoteCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketWorkflow.GetQuoteWorkflowContextAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        var userId = currentUser.UserId!.Value;
        var existingQuotes = await quoteRepository.GetByTicketIdAsync(ticket.TicketId, cancellationToken);
        var previous = existingQuotes.OrderByDescending(q => q.Version).FirstOrDefault();
        var isRequote = previous?.Status is QuoteStatus.QuoteRejected or QuoteStatus.NeedsRequote;

        if (isRequote)
            previous!.MarkNeedsRequote();

        var quote = new Quote(ticket.TicketId, request.Description, userId,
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
            ? await serviceCatalog.GetByIdsAsync(serviceIds, cancellationToken)
            : new Dictionary<Guid, ServiceCatalogItemDto>();

        var partsById = partIds.Count > 0
            ? await inventoryRead.GetPartsByIdsAsync(partIds, cancellationToken)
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
                    !string.Equals(service.DeviceType, ticket.DeviceType.ToString(), StringComparison.OrdinalIgnoreCase))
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

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (!isRequote)
                await ticketWorkflow.SubmitQuoteAsync(ticket.TicketId, userId, null, cancellationToken);

            await quoteRepository.AddAsync(quote);
            await quoteRepository.SaveChangesAsync();
        }, cancellationToken);

        var customerUserId = ticket.CustomerUserId
            ?? await customerLookup.GetUserIdByCustomerIdAsync(ticket.CustomerId, cancellationToken);
        if (customerUserId is Guid recipientId)
        {
            await notificationService.CreateAsync(
                recipientId,
                NotificationTypes.QuoteCreated,
                "Báo giá mới cần xác nhận",
                $"Phiếu {ticket.TicketCode} đã có báo giá {quote.TotalAmount:N0}đ, vui lòng xem và phản hồi.",
                "Ticket",
                ticket.TicketId);
        }

        logger.LogInformation("Tạo Quote {QuoteId} cho Ticket {TicketCode}, tổng tiền {TotalAmount}",
            quote.Id, ticket.TicketCode, quote.TotalAmount);

        return QuoteMapper.ToResponse(quote);
    }
}
