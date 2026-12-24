using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Identity.Contracts.DTOs;
using RepairShop.Application.Modules.Identity.Persistence;

namespace RepairShop.Application.Modules.Identity.Services;

internal sealed class UserLookupContractService(IUserRepository userRepository) : IUserLookupContract
{
    public async Task<UserSummaryDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId);
        return user is null ? null : Map(user);
    }

    public async Task<UserSummaryDto?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPhoneAsync(phone);
        return user is null ? null : Map(user);
    }

    public async Task<IReadOnlyDictionary<Guid, UserSummaryDto>> GetSummariesByIdsAsync(
        IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var users = await userRepository.GetByIdsAsync(userIds, cancellationToken);
        return users.ToDictionary(u => u.Id, Map);
    }

    public async Task<IReadOnlyList<Guid>> GetUserIdsByRoleAsync(string roleName, CancellationToken cancellationToken = default) =>
        await userRepository.GetUserIdsByRoleAsync(roleName, cancellationToken);

    private static UserSummaryDto Map(RepairShop.Domain.Modules.Identity.Entities.User user) =>
        new(user.Id, user.FullName, user.Email, user.Phone, user.Role?.Name ?? "Unknown", user.IsActive);
}
