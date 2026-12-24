using MediatR;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;

namespace RepairShop.Application.Modules.SLA.Queries;

internal sealed class GetSlaPoliciesQueryHandler(ISlaPolicyRepository repository)
    : IRequestHandler<GetSlaPoliciesQuery, IReadOnlyList<SlaPolicyResponse>>
{
    public async Task<IReadOnlyList<SlaPolicyResponse>> Handle(
        GetSlaPoliciesQuery request, CancellationToken cancellationToken)
        => (await repository.GetAllAsync(cancellationToken))
            .Select(policy => new SlaPolicyResponse(policy.Id, policy.StatusCode,
                policy.DeviceType, policy.DurationMinutes, policy.IsActive))
            .ToList();
}
