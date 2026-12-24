namespace RepairShop.Application.Modules.Warranty.Contracts;

public sealed record WarrantySummaryDto(
    string WarrantyCode,
    Guid TicketId,
    string TicketCode,
    string DeviceLabel,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    bool IsExpired);

public sealed record PublicWarrantyInfoDto(
    string WarrantyCode,
    string TicketCode,
    string DeviceLabel,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Terms,
    string Status,
    bool IsExpired,
    string? PackageName);

public sealed record WarrantyPackageSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    int DurationMonths,
    string Terms,
    bool IsActive);

public interface IWarrantyReadContract
{
    Task<bool> ExistsForTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task<List<WarrantySummaryDto>> GetByCustomerIdAsync(
        Guid customerId, CancellationToken cancellationToken = default);
    Task<PublicWarrantyInfoDto?> GetByWarrantyCodeForPublicAsync(
        string warrantyCode, CancellationToken cancellationToken = default);
    Task<List<WarrantyPackageSummaryDto>> GetActivePackagesAsync(
        CancellationToken cancellationToken = default);
}
