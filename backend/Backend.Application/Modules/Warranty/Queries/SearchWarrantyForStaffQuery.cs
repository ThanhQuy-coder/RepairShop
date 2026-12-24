using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Application.Modules.Warranty.Queries;

public sealed record StaffWarrantyLookupResponse(
    string WarrantyCode, Guid TicketId, string TicketCode, Guid CustomerId,
    string CustomerName, string CustomerPhone, Guid DeviceId, string DeviceLabel,
    DateOnly StartDate, DateOnly EndDate, string Status);

public sealed record SearchWarrantyForStaffQuery(string? Phone, string? WarrantyCode)
    : IRequest<List<StaffWarrantyLookupResponse>>;

internal sealed class SearchWarrantyForStaffQueryHandler(
    IWarrantyRepository warrantyRepository,
    ICustomerLookupContract customerLookup,
    ITicketLookupContract ticketLookup)
    : IRequestHandler<SearchWarrantyForStaffQuery, List<StaffWarrantyLookupResponse>>
{
    public async Task<List<StaffWarrantyLookupResponse>> Handle(
        SearchWarrantyForStaffQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Phone) && string.IsNullOrWhiteSpace(request.WarrantyCode))
            throw new DomainException("Vui lòng nhập số điện thoại hoặc mã bảo hành.");

        var normalizedPhone = request.Phone is null
            ? null
            : new string(request.Phone.Where(char.IsDigit).ToArray());

        List<Domain.Modules.Warranty.Entities.Warranty> warranties;
        IReadOnlyDictionary<Guid, TicketWarrantyDisplayDto> ticketsById;

        if (!string.IsNullOrWhiteSpace(normalizedPhone))
        {
            var customer = await customerLookup.GetByPhoneAsync(normalizedPhone, cancellationToken);
            if (customer is null)
                return [];

            var customerTickets = await ticketLookup.GetWarrantyDisplayByCustomerIdAsync(customer.Id, cancellationToken);
            if (customerTickets.Count == 0)
                return [];

            ticketsById = customerTickets.ToDictionary(t => t.TicketId);
            warranties = await warrantyRepository.GetByTicketIdsAsync(ticketsById.Keys, cancellationToken);
            if (!string.IsNullOrWhiteSpace(request.WarrantyCode))
            {
                var code = request.WarrantyCode.Trim();
                warranties = warranties.Where(w => w.WarrantyCode == code).ToList();
            }
        }
        else if (!string.IsNullOrWhiteSpace(request.WarrantyCode))
        {
            warranties = await warrantyRepository.SearchByCodeAsync(request.WarrantyCode.Trim(), cancellationToken);
            ticketsById = await ticketLookup.GetWarrantyDisplayByTicketIdsAsync(
                warranties.Select(w => w.RepairTicketId), cancellationToken);
        }
        else
        {
            warranties = await warrantyRepository.GetRecentAsync(50, cancellationToken);
            ticketsById = await ticketLookup.GetWarrantyDisplayByTicketIdsAsync(
                warranties.Select(w => w.RepairTicketId), cancellationToken);
        }

        return warranties
            .Where(w => ticketsById.ContainsKey(w.RepairTicketId))
            .OrderByDescending(w => w.StartDate)
            .Take(50)
            .Select(w =>
            {
                var t = ticketsById[w.RepairTicketId];
                return new StaffWarrantyLookupResponse(
                    w.WarrantyCode, t.TicketId, t.TicketCode, t.CustomerId,
                    t.CustomerName, t.CustomerPhone, t.DeviceId, t.DeviceLabel,
                    w.StartDate, w.EndDate, w.Status.ToString());
            })
            .ToList();
    }
}
