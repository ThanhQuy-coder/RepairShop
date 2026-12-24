using RepairShop.Domain.Common.Enums;

namespace RepairShop.Application.Modules.Devices.Contracts.DTOs;

public sealed record DeviceSummaryDto(
    Guid Id,
    Guid CustomerId,
    Guid? DeviceModelId,
    DeviceType DeviceType,
    string Brand,
    string Model,
    string? SerialNumber);
