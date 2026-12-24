using RepairShop.Application.Modules.Inspections.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Inspections.Enums;

namespace RepairShop.Application.Modules.Inspections.Services;

internal sealed class TicketInspectionGateService(IInspectionRepository inspectionRepository)
    : ITicketInspectionGate
{
    public async Task EnsureInspectionsCompleteAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var functional = await inspectionRepository.GetResultAsync(ticketId, InspectionType.Functional);
        var appearance = await inspectionRepository.GetResultAsync(ticketId, InspectionType.Appearance);
        var verification = await inspectionRepository.GetResultAsync(ticketId, InspectionType.RepairVerification);

        if (functional is null || appearance is null || verification is null)
            throw new DomainException("Vui lòng hoàn tất đủ 3 checklist trước khi QA đạt.");

        if (functional.Items.Any(x => x.Status is "Fail" or "NotTested") ||
            appearance.Items.Any(x => x.Status == "Unknown") ||
            verification.Items.Any(x => x.Status != "Fixed"))
            throw new DomainException("Checklist còn mục chưa đạt hoặc chưa xác nhận, không thể QA đạt.");
    }
}
