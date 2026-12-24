using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Tickets.Queries;

internal sealed class GetTicketStatusHistoryQueryHandler(
    IRepairTicketRepository ticketRepository,
    ICustomerLookupContract customerLookup,
    IUserLookupContract userLookup,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTicketStatusHistoryQuery, List<StatusHistoryResponse>>
{
    public async Task<List<StatusHistoryResponse>> Handle(GetTicketStatusHistoryQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (currentUser.Role == Roles.Customer)
        {
            var customer = currentUser.UserId is null
                ? null
                : await customerLookup.GetByUserIdAsync(currentUser.UserId.Value, cancellationToken);
            TicketAccessGuard.EnsureCustomerOwnsTicket(ticket, customer?.Id);
        }
        else if (currentUser.Role == Roles.Technician)
        {
            TicketAccessGuard.EnsureCanAccess(ticket, currentUser);
        }

        var ordered = ticket.StatusHistories.OrderBy(h => h.ChangedAt).ToList();
        var userIds = ordered.Select(h => h.ChangedByUserId).Distinct().ToList();
        var users = await userLookup.GetSummariesByIdsAsync(userIds, cancellationToken);

        var result = new List<StatusHistoryResponse>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var current = ordered[i];
            var fromStatus = i == 0 ? null : ordered[i - 1].Status.Code;
            var changedByName = users.TryGetValue(current.ChangedByUserId, out var u)
                ? u.FullName
                : string.Empty;

            result.Add(new StatusHistoryResponse(
                ticket.Id, fromStatus, current.Status.Code,
                changedByName, current.ChangedAt, current.Note));
        }

        return result;
    }
}
