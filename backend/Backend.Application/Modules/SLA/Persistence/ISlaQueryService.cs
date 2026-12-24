using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.SLA.Enums;

namespace RepairShop.Application.Modules.SLA.Persistence;

internal interface ISlaQueryService
{
    Task<SlaSummaryResponse> GetSummaryAsync(
        Guid? technicianId, Guid? receptionistId, CancellationToken cancellationToken);

    Task<SlaTicketListResponse> GetTicketsAsync(
        SLAStatus? slaStatus, string? statusCode, DeviceType? deviceType,
        Guid? technicianId, Guid? receptionistId,
        int page, int pageSize, CancellationToken cancellationToken);

    Task<SlaAnalyticsResponse> GetAnalyticsAsync(CancellationToken cancellationToken);

    Task<SlaMyTicketsResponse> GetMyTicketsAsync(
        Guid technicianId, CancellationToken cancellationToken);
}
