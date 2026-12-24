using MediatR;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.SLA.Enums;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.SLA.Queries;

public sealed record GetSlaTicketsQuery(
    SLAStatus? SlaStatus,
    string? StatusCode,
    DeviceType? DeviceType,
    int Page = 1,
    int PageSize = 10) : IRequest<SlaTicketListResponse>;

internal sealed class GetSlaTicketsQueryHandler(
    ISlaQueryService queryService,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSlaTicketsQuery, SlaTicketListResponse>
{
    public Task<SlaTicketListResponse> Handle(
        GetSlaTicketsQuery request, CancellationToken cancellationToken)
    {
        Guid? technicianId = currentUser.Role == Roles.Technician ? currentUser.UserId : null;
        Guid? receptionistId = currentUser.Role == Roles.Receptionist ? currentUser.UserId : null;

        return queryService.GetTicketsAsync(
            request.SlaStatus,
            request.StatusCode,
            request.DeviceType,
            technicianId,
            receptionistId,
            request.Page,
            request.PageSize,
            cancellationToken);
    }
}
