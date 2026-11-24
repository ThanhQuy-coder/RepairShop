using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using RepairShop.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace RepairShop.Infrastructure.Identity;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId
    {
        get
        {
            var sub = _httpContextAccessor.HttpContext?.User
                .FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(sub, out var id) ? id : null;
        }
    }

    public string? Email =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email);

    public string? Role =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue("role")
        ?? _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role)
        ?? _httpContextAccessor.HttpContext?.User.FindFirstValue("http://schemas.microsoft.com/ws/2008/06/identity/claims/role");

    public string? Phone =>
        _httpContextAccessor.HttpContext?.User
            .FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.PhoneNumber);
}