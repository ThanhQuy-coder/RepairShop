using RepairShop.Application.Modules.Identity.Contracts.DTOs;

namespace RepairShop.Application.Modules.Identity.Contracts;

public interface IUserLookupContract
{
    Task<UserSummaryDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserSummaryDto?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, UserSummaryDto>> GetSummariesByIdsAsync(
        IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetUserIdsByRoleAsync(string roleName, CancellationToken cancellationToken = default);
}
