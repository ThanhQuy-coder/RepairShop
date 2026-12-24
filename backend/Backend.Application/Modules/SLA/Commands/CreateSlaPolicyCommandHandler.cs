using MediatR;
using RepairShop.Application.Modules.SLA.DTOs;
using RepairShop.Application.Modules.SLA.Persistence;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.SLA.Entities;

namespace RepairShop.Application.Modules.SLA.Commands;

internal sealed class CreateSlaPolicyCommandHandler(ISlaPolicyRepository repository)
    : IRequestHandler<CreateSlaPolicyCommand, SlaPolicyResponse>
{
    public async Task<SlaPolicyResponse> Handle(
        CreateSlaPolicyCommand request, CancellationToken cancellationToken)
    {
        if (await repository.ExistsAsync(request.StatusCode, request.DeviceType, cancellationToken))
            throw new InvalidTicketOperationException("Đã tồn tại chính sách SLA cho tổ hợp này.");

        var policy = new SLAPolicy(request.StatusCode, request.DeviceType, request.DurationMinutes);
        await repository.AddAsync(policy, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return new SlaPolicyResponse(policy.Id, policy.StatusCode, policy.DeviceType,
            policy.DurationMinutes, policy.IsActive);
    }
}
