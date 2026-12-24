namespace RepairShop.Application.Modules.Inventory.Contracts.DTOs;

public sealed record PartSummaryDto(
    Guid Id,
    string Name,
    string Sku,
    string? Category,
    string? CompatibleDeviceType,
    decimal CostPrice,
    decimal UnitPrice,
    string Unit,
    int MinStockThreshold,
    bool IsActive,
    bool IsDeleted);

public sealed record ExportedPartSnapshotDto(
    Guid PartId,
    string PartName,
    string Sku,
    decimal UnitPrice,
    decimal CostPrice,
    int QuantityExported,
    int RemainingQuantity);

public sealed record InventoryDashboardStatsDto(
    int TotalParts,
    int LowStockCount,
    int OutOfStockCount);
