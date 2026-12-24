namespace RepairShop.Application.Modules.Identity.Contracts.DTOs;

public sealed record UserSummaryDto(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    string RoleName,
    bool IsActive);
