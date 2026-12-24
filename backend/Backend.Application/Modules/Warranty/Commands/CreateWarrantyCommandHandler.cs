using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Warranty.DTOs;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Application.Modules.Warranty.Commands;

internal sealed class CreateWarrantyCommandHandler(
    ITicketWorkflowContract ticketWorkflow,
    IWarrantyRepository warrantyRepository,
    IWarrantyCodeGenerator codeGenerator,
    IWarrantyPackageRepository packageRepository)
    : IRequestHandler<CreateWarrantyCommand, WarrantyResponse>
{
    public async Task<WarrantyResponse> Handle(CreateWarrantyCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketWorkflow.GetWarrantyContextAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (ticket.StatusCode != RepairStatusCodes.Delivered)
            throw new DomainException("Chỉ tạo thông tin bảo hành sau khi thiết bị đã được bàn giao (DELIVERED).");

        if (await warrantyRepository.ExistsByTicketIdAsync(ticket.TicketId, cancellationToken))
            throw new DomainException("Ticket này đã có thông tin bảo hành.");

        var package = await packageRepository.GetByIdAsync(request.WarrantyPackageId)
            ?? throw new NotFoundException("Gói bảo hành", request.WarrantyPackageId);
        if (!package.IsActive)
            throw new DomainException("Gói bảo hành đã ngừng hoạt động.");

        var code = await codeGenerator.GenerateUniqueCodeAsync();
        var startDate = DateOnly.FromDateTime(ticket.DeliveredAt ?? DateTime.UtcNow);
        var endDate = startDate.AddMonths(package.DurationMonths);

        var warranty = new Domain.Modules.Warranty.Entities.Warranty(
            code, ticket.TicketId, startDate, endDate, package.Terms, package.Id);

        await warrantyRepository.AddAsync(warranty, cancellationToken);
        await warrantyRepository.SaveChangesAsync(cancellationToken);

        return new WarrantyResponse(
            warranty.WarrantyCode, ticket.TicketId, warranty.StartDate, warranty.EndDate,
            warranty.Terms, warranty.Status.ToString(), warranty.IsExpired(), warranty.WarrantyPackageId);
    }
}
