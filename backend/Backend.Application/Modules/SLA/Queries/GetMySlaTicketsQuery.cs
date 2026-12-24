using MediatR;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;

namespace RepairShop.Application.Modules.SLA.Queries;

public sealed record GetMySlaTicketsQuery : IRequest<SlaMyTicketsResponse>;

internal sealed class GetMySlaTicketsQueryHandler(
    ISlaQueryService queryService,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMySlaTicketsQuery, SlaMyTicketsResponse>
{
    public Task<SlaMyTicketsResponse> Handle(
        GetMySlaTicketsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not Guid technicianId)
            return Task.FromResult(new SlaMyTicketsResponse(0, 0, 0, [], []));

        return queryService.GetMyTicketsAsync(technicianId, cancellationToken);
    }
}
