using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Appointments.Enums;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class ConvertAppointmentToTicketCommandHandler(
    IAppointmentRepository appointmentRepo,
    ITicketWorkflowContract ticketWorkflow,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
    : IRequestHandler<ConvertAppointmentToTicketCommand, TicketResponse>
{
    public async Task<TicketResponse> Handle(ConvertAppointmentToTicketCommand request, CancellationToken cancellationToken)
    {
        var appointment = await appointmentRepo.GetByIdAsync(request.AppointmentId)
            ?? throw new NotFoundException("Lịch hẹn", request.AppointmentId);

        if (appointment.HandledByUserId != currentUser.UserId)
            throw new DomainException("Chỉ nhân viên đã xử lý lịch hẹn mới có thể chuyển sang phiếu sửa chữa.");

        if (appointment.Status != AppointmentStatus.Arrived)
            throw new DomainException("Lịch hẹn này đã được tiếp nhận hoặc chưa đến bước tiếp nhận.");

        if (appointment.Type == AppointmentType.WarrantyRevisit && appointment.ParentTicketId is null)
            throw new DomainException("Lịch hẹn bảo hành chưa liên kết phiếu gốc.");

        var customerId = request.CustomerId;
        var deviceId = request.DeviceId;
        Guid? parentTicketId = appointment.ParentTicketId;

        if (appointment.Type == AppointmentType.WarrantyRevisit)
        {
            var parent = await ticketWorkflow.GetWarrantyContextAsync(appointment.ParentTicketId!.Value, cancellationToken)
                ?? throw new NotFoundException("Phiếu sửa chữa gốc", appointment.ParentTicketId.Value);
            customerId = parent.CustomerId;
            deviceId = parent.DeviceId;
        }

        if (customerId is null || deviceId is null)
            throw new DomainException("Cần xác định khách hàng và thiết bị trước khi tạo phiếu.");

        TicketResponse? ticket = null;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await appointmentRepo.AcquireConversionLockAsync(appointment.Id, cancellationToken);

            if (appointment.Type == AppointmentType.WarrantyRevisit &&
                await ticketWorkflow.HasWarrantyChildTicketAsync(appointment.ParentTicketId!.Value, cancellationToken))
                throw new DomainException("Lịch hẹn bảo hành này đã được tiếp nhận, không thể tạo thêm phiếu.");

            ticket = await ticketWorkflow.CreateTicketFromAppointmentAsync(
                new CreateTicketFromAppointmentRequest(
                    customerId.Value,
                    deviceId.Value,
                    appointment.IssueDescription ?? "Theo lịch hẹn đã đặt trước",
                    parentTicketId),
                cancellationToken);

            appointment.MarkComplete();
            appointmentRepo.Update(appointment);
            await appointmentRepo.SaveChangesAsync();
        }, cancellationToken);

        return ticket!;
    }
}
