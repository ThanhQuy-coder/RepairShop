namespace RepairShop.Application.Modules.Customers.Contracts.DTOs;

public sealed record CustomerSummaryDto(
    Guid Id,
    Guid? UserId,
    string FullName,
    string Phone,
    string? Email,
    string? Address);
