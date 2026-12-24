namespace RepairShop.Application.Modules.Catalog.Contracts.DTOs;

public sealed record ServiceCatalogItemDto(
    Guid Id,
    string Name,
    string? Description,
    decimal? BasePrice,
    string? DeviceType,
    string? ImageUrl,
    bool IsActive,
    bool IsDeleted);
