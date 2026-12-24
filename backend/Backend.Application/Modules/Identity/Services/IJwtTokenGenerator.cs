using RepairShop.Domain.Modules.Identity.Entities;

namespace RepairShop.Application.Modules.Identity.Services;

internal interface IJwtTokenGenerator
{
    string GenerateAccessToken(User user, string roleName, string phone);
}
