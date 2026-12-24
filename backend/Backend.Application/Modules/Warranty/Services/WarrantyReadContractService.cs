using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Warranty.Contracts;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Domain.Modules.Warranty.Enums;

namespace RepairShop.Application.Modules.Warranty.Services;

internal sealed class WarrantyReadContractService(
    IWarrantyRepository warrantyRepository,
    IWarrantyPackageRepository packageRepository,
    ITicketLookupContract ticketLookup)
    : IWarrantyReadContract
{
    public Task<bool> ExistsForTicketAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        warrantyRepository.ExistsByTicketIdAsync(ticketId, cancellationToken);

    public async Task<List<WarrantySummaryDto>> GetByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default)
    {
        var tickets = await ticketLookup.GetWarrantyDisplayByCustomerIdAsync(customerId, cancellationToken);
        if (tickets.Count == 0)
            return [];

        var ticketMap = tickets.ToDictionary(t => t.TicketId);
        var warranties = await warrantyRepository.GetByTicketIdsAsync(ticketMap.Keys, cancellationToken);

        return warranties
            .OrderByDescending(w => w.StartDate)
            .Select(w =>
            {
                var ticket = ticketMap[w.RepairTicketId];
                return new WarrantySummaryDto(
                    w.WarrantyCode,
                    ticket.TicketId,
                    ticket.TicketCode,
                    ticket.DeviceLabel,
                    w.StartDate,
                    w.EndDate,
                    w.Status.ToString(),
                    w.IsExpired());
            })
            .ToList();
    }

    public async Task<PublicWarrantyInfoDto?> GetByWarrantyCodeForPublicAsync(
        string warrantyCode, CancellationToken cancellationToken = default)
    {
        var found = await warrantyRepository.GetByCodeWithPackageAsync(warrantyCode, cancellationToken);
        if (found is null)
            return null;

        var (warranty, packageName) = found.Value;
        var tickets = await ticketLookup.GetWarrantyDisplayByTicketIdsAsync([warranty.RepairTicketId], cancellationToken);
        if (!tickets.TryGetValue(warranty.RepairTicketId, out var ticket))
            return null;

        var isExpired = warranty.IsExpired();
        var status = warranty.Status == WarrantyStatus.Voided
            ? "Voided"
            : isExpired
                ? "Expired"
                : "Active";

        return new PublicWarrantyInfoDto(
            warranty.WarrantyCode,
            ticket.TicketCode,
            ticket.DeviceLabel,
            warranty.StartDate,
            warranty.EndDate,
            warranty.Terms,
            status,
            isExpired,
            packageName);
    }

    public async Task<List<WarrantyPackageSummaryDto>> GetActivePackagesAsync(
        CancellationToken cancellationToken = default)
    {
        var packages = await packageRepository.SearchAsync(true);
        return packages
            .Select(p => new WarrantyPackageSummaryDto(p.Id, p.Name, p.Description, p.DurationMonths, p.Terms, p.IsActive))
            .ToList();
    }
}
