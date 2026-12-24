using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Warranty.Enums;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Warranty.Commands;

internal sealed class CreateWarrantyClaimCommandHandler(
    ITicketWorkflowContract ticketWorkflow,
    IWarrantyRepository warrantyRepository,
    ICustomerLookupContract customerLookup,
    IAppointmentBookingContract appointmentBooking,
    ICurrentUserService currentUser,
    ILogger<CreateWarrantyClaimCommandHandler> logger)
    : IRequestHandler<CreateWarrantyClaimCommand, AppointmentResponse>
{
    public async Task<AppointmentResponse> Handle(
        CreateWarrantyClaimCommand request, CancellationToken cancellationToken)
    {
        var parentTicket = await ticketWorkflow.GetWarrantyContextAsync(request.ParentTicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa gốc", request.ParentTicketId);

        if (currentUser.Role == Roles.Customer)
        {
            if (parentTicket.CustomerUserId is null || parentTicket.CustomerUserId != currentUser.UserId)
                throw new ForbiddenException("Bạn không có quyền truy cập phiếu sửa chữa này.");
        }

        if (parentTicket.StatusCode != RepairStatusCodes.Delivered)
            throw new DomainException("Chỉ tạo yêu cầu bảo hành cho ticket đã bàn giao.");

        var warranty = await warrantyRepository.GetByTicketIdAsync(parentTicket.TicketId, cancellationToken)
            ?? throw new DomainException("Ticket này không có thông tin bảo hành.");

        if (warranty.Status == WarrantyStatus.Voided)
            throw new DomainException("Bảo hành của ticket này đã bị hủy.");

        if (warranty.IsExpired())
            throw new DomainException("Bảo hành đã hết hạn, không thể tạo yêu cầu bảo hành.");

        if (await appointmentBooking.HasOpenWarrantyAppointmentAsync(parentTicket.TicketId, cancellationToken))
            throw new DomainException("Phiếu này đã có một lịch hẹn bảo hành đang xử lý.");

        var customerRecord = await customerLookup.GetByIdAsync(parentTicket.CustomerId, cancellationToken)
            ?? throw new NotFoundException("Khách hàng", parentTicket.CustomerId);

        var appointment = await appointmentBooking.CreateAppointmentAsync(
            new BookAppointmentRequest(
                customerRecord.FullName,
                customerRecord.Phone,
                request.AppointmentDate,
                request.TimeSlotId,
                parentTicket.CustomerId,
                parentTicket.DeviceType,
                parentTicket.DeviceBrand,
                parentTicket.DeviceModel,
                request.IssueReported.Trim(),
                parentTicket.DeviceSerialNumber,
                "WarrantyRevisit",
                parentTicket.TicketId),
            cancellationToken);

        logger.LogInformation("Tạo lịch hẹn bảo hành {AppointmentId} cho ticket gốc {ParentTicketId}.",
            appointment.Id, parentTicket.TicketId);
        return appointment;
    }
}
