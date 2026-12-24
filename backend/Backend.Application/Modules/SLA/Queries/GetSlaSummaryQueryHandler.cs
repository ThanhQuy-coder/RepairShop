using MediatR;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.SLA.Queries;

internal sealed class GetSlaSummaryQueryHandler(
    ISlaQueryService queryService,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSlaSummaryQuery, SlaSummaryResponse>
{
    public Task<SlaSummaryResponse> Handle(
        GetSlaSummaryQuery request, CancellationToken cancellationToken)
    {
        Guid? technicianId = currentUser.Role == Roles.Technician ? currentUser.UserId : null;
        Guid? receptionistId = currentUser.Role == Roles.Receptionist ? currentUser.UserId : null;

        return queryService.GetSummaryAsync(technicianId, receptionistId, cancellationToken);
    }
}
