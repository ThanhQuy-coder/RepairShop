namespace RepairShop.Application.Modules.Diagnostics.Contracts.DTOs;

public sealed record DiagnosisSymptomDto(
    Guid Id,
    string Name,
    string DeviceType,
    bool IsActive,
    int SortOrder);
