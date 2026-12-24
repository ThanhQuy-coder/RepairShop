using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Warranty.Persistence;

namespace RepairShop.Infrastructure.Modules.Warranty.Persistence;

internal sealed class WarrantyRepository(IWarrantyDbContext context) : IWarrantyRepository
{
    public Task<Domain.Modules.Warranty.Entities.Warranty?> GetByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Warranties.AsNoTracking()
            .FirstOrDefaultAsync(w => w.RepairTicketId == ticketId, cancellationToken);

    public Task<bool> ExistsByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Warranties.AnyAsync(w => w.RepairTicketId == ticketId, cancellationToken);

    public async Task<List<Domain.Modules.Warranty.Entities.Warranty>> GetByTicketIdsAsync(
        IEnumerable<Guid> ticketIds, CancellationToken cancellationToken = default)
    {
        var ids = ticketIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];

        return await context.Warranties.AsNoTracking()
            .Where(w => ids.Contains(w.RepairTicketId))
            .OrderByDescending(w => w.StartDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<(Domain.Modules.Warranty.Entities.Warranty Warranty, string? PackageName)?> GetByCodeWithPackageAsync(
        string warrantyCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(warrantyCode))
            return null;

        var code = warrantyCode.Trim();
        var row = await (
            from w in context.Warranties.AsNoTracking()
            join p in context.WarrantyPackages.AsNoTracking() on w.WarrantyPackageId equals p.Id into pkgGroup
            from p in pkgGroup.DefaultIfEmpty()
            where w.WarrantyCode == code
            select new { Warranty = w, PackageName = p != null ? p.Name : null })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : (row.Warranty, row.PackageName);
    }

    public Task<List<Domain.Modules.Warranty.Entities.Warranty>> SearchByCodeAsync(
        string warrantyCode, CancellationToken cancellationToken = default) =>
        context.Warranties.AsNoTracking()
            .Where(w => w.WarrantyCode == warrantyCode)
            .OrderByDescending(w => w.StartDate)
            .Take(50)
            .ToListAsync(cancellationToken);

    public Task<List<Domain.Modules.Warranty.Entities.Warranty>> GetRecentAsync(
        int limit, CancellationToken cancellationToken = default) =>
        context.Warranties.AsNoTracking()
            .OrderByDescending(w => w.StartDate)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        Domain.Modules.Warranty.Entities.Warranty warranty, CancellationToken cancellationToken = default) =>
        await context.Warranties.AddAsync(warranty, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
