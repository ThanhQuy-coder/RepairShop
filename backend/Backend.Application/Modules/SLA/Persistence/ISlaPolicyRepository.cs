using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.SLA.Entities;

namespace RepairShop.Application.Modules.SLA.Persistence;

internal interface ISlaPolicyRepository
{
    Task<IReadOnlyList<SLAPolicy>> GetAllAsync(CancellationToken cancellationToken);
    Task<bool> ExistsAsync(string statusCode, DeviceType? deviceType, CancellationToken cancellationToken);
    Task<SLAPolicy?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<SLAPolicy?> FindBestMatchingActiveAsync(
        string statusCode, DeviceType deviceType, CancellationToken cancellationToken = default);
    Task AddAsync(SLAPolicy policy, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
