using MediatR;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Inventory.Persistence;

namespace RepairShop.Application.Modules.Inventory.Queries;

public record InventoryTransactionView(
    Guid Id, Guid PartId, string PartName, string Type, int Quantity,
    Guid? RelatedTicketId, string PerformedByName, DateTime CreatedAt);

public record TransactionListResponse(List<InventoryTransactionView> Items, int Total);

public record GetInventoryTransactionsQuery(
    Guid? PartId, string? Type, DateTime? FromDate, DateTime? ToDate, int Page = 1, int PageSize = 20)
    : IRequest<TransactionListResponse>;

internal sealed class GetInventoryTransactionsQueryHandler(
    IInventoryRepository inventoryRepository,
    IUserLookupContract userLookup) : IRequestHandler<GetInventoryTransactionsQuery, TransactionListResponse>
{
    public async Task<TransactionListResponse> Handle(GetInventoryTransactionsQuery request, CancellationToken cancellationToken)
    {
        var (rawItems, total) = await inventoryRepository.SearchTransactionsAsync(
            request.PartId, request.Type, request.FromDate, request.ToDate, request.Page, request.PageSize);

        var userIds = rawItems.Select(x => x.PerformedByUserId).Distinct().ToList();
        var users = userIds.Count > 0
            ? await userLookup.GetSummariesByIdsAsync(userIds, cancellationToken)
            : new Dictionary<Guid, RepairShop.Application.Modules.Identity.Contracts.DTOs.UserSummaryDto>();

        var items = rawItems.Select(x => new InventoryTransactionView(
            x.Id,
            x.PartId,
            x.PartName,
            x.Type,
            x.Quantity,
            x.RelatedTicketId,
            users.TryGetValue(x.PerformedByUserId, out var u) ? u.FullName : "Unknown",
            x.CreatedAt)).ToList();

        return new TransactionListResponse(items, total);
    }
}