using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Exceptions;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class CreateTicketCommandHandler(
    ICustomerLookupContract customerRepository,
    IDeviceLookupContract deviceRepository,
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ITicketCodeGenerator codeGenerator,
    ICurrentUserService currentUser,
    ILogger<CreateTicketCommandHandler> logger)
    : IRequestHandler<CreateTicketCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(CreateTicketCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new NotFoundException("Khách hàng", request.CustomerId);

        var device = await deviceRepository.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new NotFoundException("Thiết bị", request.DeviceId);

        if (device.CustomerId != customer.Id)
            throw new DeviceOwnershipMismatchException(device.Id, customer.Id);

        var activeTicket = await ticketRepository.GetActiveTicketByDeviceIdAsync(device.Id);
        if (activeTicket is not null && activeTicket.Id != request.ParentTicketId)
            throw new DeviceAlreadyHasActiveTicketException(device.Id);

        var ticketCode = await codeGenerator.GenerateUniqueCodeAsync();
        var checkedInStatus = await statusRepository.GetByCodeAsync(RepairStatusCodes.CheckedIn);

        var receptionistId = currentUser.UserId
            ?? throw new UnauthorizedAccessException("Không xác định được nhân viên tiếp nhận từ token.");

        var ticket = new RepairTicket(
            ticketCode,
            customer.Id,
            device.Id,
            receptionistId,
            request.IssueDescription,
            checkedInStatus, request.DiagnosticDeposit, request.ParentTicketId);

        if (!string.IsNullOrWhiteSpace(request.ConditionNotes) || !string.IsNullOrWhiteSpace(request.RiskWarning))
            ticket.RecordIntakeCondition(request.ConditionNotes, request.RiskWarning);

        if (!string.IsNullOrWhiteSpace(request.Notes))
            ticket.AddNote(request.Notes);

        ticket.RecordInitialStatusHistory(receptionistId);

        await ticketRepository.AddAsync(ticket);
        await ticketRepository.SaveChangesAsync();

        logger.LogInformation("Tạo mới RepairTicket {TicketCode} cho Customer {CustomerId}, Device {DeviceId}",
            ticket.TicketCode, customer.Id, device.Id);

        return TicketMapper.ToResponse(ticket, customer: customer, device: device);
    }
}
