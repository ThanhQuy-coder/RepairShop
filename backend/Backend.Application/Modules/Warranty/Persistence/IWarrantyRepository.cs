using RepairShop.Domain.Modules.Warranty.Entities;

namespace RepairShop.Application.Modules.Warranty.Persistence;

internal interface IWarrantyRepository
{
    Task<Domain.Modules.Warranty.Entities.Warranty?> GetByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default);
    Task<List<Domain.Modules.Warranty.Entities.Warranty>> GetByTicketIdsAsync(
        IEnumerable<Guid> ticketIds, CancellationToken cancellationToken = default);
    Task<(Domain.Modules.Warranty.Entities.Warranty Warranty, string? PackageName)?> GetByCodeWithPackageAsync(
        string warrantyCode, CancellationToken cancellationToken = default);
    Task<List<Domain.Modules.Warranty.Entities.Warranty>> SearchByCodeAsync(
        string warrantyCode, CancellationToken cancellationToken = default);
    Task<List<Domain.Modules.Warranty.Entities.Warranty>> GetRecentAsync(
        int limit, CancellationToken cancellationToken = default);
    Task AddAsync(Domain.Modules.Warranty.Entities.Warranty warranty, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
