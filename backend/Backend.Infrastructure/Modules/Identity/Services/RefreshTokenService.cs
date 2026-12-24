using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RepairShop.Application.Modules.Identity.Contracts;
using RepairShop.Application.Modules.Identity.DTOs;
using RepairShop.Application.Modules.Identity.Exceptions;
using RepairShop.Application.Modules.Identity.Services;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Infrastructure.Identity;
using RepairShop.Infrastructure.Modules.Identity.Persistence;

namespace RepairShop.Infrastructure.Modules.Identity.Services;

internal sealed class RefreshTokenService(
    IIdentityDbContext db,
    IJwtTokenGenerator jwt,
    IOptions<JwtSettings> settings) : IRefreshTokenService
{
    private readonly JwtSettings _settings = settings.Value;

    public async Task<(AuthResponse Response, string RefreshToken)> IssueAsync(
        string email, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.Email == email, cancellationToken)
            ?? throw new InvalidCredentialsException();
        return await CreateAsync(user, cancellationToken);
    }

    public async Task<string> IssueRefreshTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshTokens.Add(
            new RefreshToken(userId, Hash(raw),
                DateTime.UtcNow.AddDays(_settings.RefreshTokenExpiryDays)));
        await db.SaveChangesAsync(cancellationToken);
        return raw;
    }

    public async Task<(AuthResponse Response, string RefreshToken)> RotateAsync(
        string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens
            .Include(x => x.User).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (stored is null || !stored.IsActive || !stored.User.IsActive)
            throw new InvalidCredentialsException();

        stored.Revoke();
        return await CreateAsync(stored.User, cancellationToken);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (stored is null) return;
        stored.Revoke();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<(AuthResponse Response, string RefreshToken)> CreateAsync(
        User user, CancellationToken cancellationToken)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var role = user.Role?.Name ?? "Customer";
        var expiresIn = _settings.ExpiryMinutes * 60;
        db.RefreshTokens.Add(
            new RefreshToken(user.Id, Hash(raw),
                DateTime.UtcNow.AddDays(_settings.RefreshTokenExpiryDays)));
        await db.SaveChangesAsync(cancellationToken);
        return (new AuthResponse(jwt.GenerateAccessToken(user, role, user.Phone!), expiresIn, role, user.Email, user.Id), raw);
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
