using System.Security.Cryptography;
using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Appointments.Contracts.Events;
using RepairShop.Application.Modules.Appointments.Mappings;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Appointments.Services;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Appointments.Entities;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class CreateAppointmentCommandHandler(
    ITimeSlotConfigRepository slotRepo,
    IAppointmentRepository appointmentRepo,
    IPostCommitEventBuffer postCommitEvents,
    IUnitOfWork unitOfWork,
    ILogger<CreateAppointmentCommandHandler> logger,
    IBusinessClock clock,
    IOtpGenerator otpGenerator)
    : IRequestHandler<CreateAppointmentCommand, AppointmentResponse>
{
    public async Task<AppointmentResponse> Handle(CreateAppointmentCommand request, CancellationToken cancellationToken)
    {
        var slot = await slotRepo.GetByIdAsync(request.TimeSlotId)
            ?? throw new NotFoundException("Khung giờ", request.TimeSlotId);

        if (!slot.IsActive)
            throw new DomainException("Khung giờ này hiện không còn hoạt động.");

        if (!slot.AppliesTo(request.AppointmentDate))
            throw new DomainException("Khung giờ này không áp dụng cho ngày đã chọn.");

        var requestedLocalTime = request.AppointmentDate.ToDateTime(slot.SlotStart);
        if (requestedLocalTime <= clock.Now.DateTime)
            throw new DomainException("Thời gian hẹn phải ở tương lai theo múi giờ cửa hàng.");

        Appointment? appointment = null;
        var lookupToken = otpGenerator.GenerateNumericOtp();
        var lookupHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(lookupToken)));

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await appointmentRepo.AcquireSlotLockAsync(request.AppointmentDate, request.TimeSlotId, cancellationToken);

            var booked = await appointmentRepo.CountBookedAsync(request.AppointmentDate, request.TimeSlotId);
            if (booked >= slot.MaxCapacity)
                throw new DomainException("SLOT_FULL: Khung giờ này đã đầy, vui lòng chọn khung giờ khác.");

            var normalizedPhone = new string(request.Phone.Where(char.IsDigit).ToArray());
            appointment = new Appointment(request.FullName, normalizedPhone, request.AppointmentDate, request.TimeSlotId,
                request.CustomerId,
                deviceType: request.DeviceType,
                brand: request.Brand,
                model: request.Model,
                serialNumber: request.Serial,
                issueDescription: request.IssueDescription,
                lookupTokenHash: lookupHash,
                type: request.Type,
                parentTicketId: request.ParentTicketId);

            await appointmentRepo.AddAsync(appointment);
            postCommitEvents.Enqueue(new AppointmentCreatedNotificationEvent(
                appointment.Id, request.FullName, request.AppointmentDate));

            await appointmentRepo.SaveChangesAsync();
        }, cancellationToken);

        logger.LogInformation("Tạo Appointment {AppointmentId} cho {FullName} ngày {Date}, slot {SlotId}",
            appointment!.Id, appointment.FullName, appointment.AppointmentDate, request.TimeSlotId);

        return appointment.ToResponse(includeLookupToken: true, lookupToken);
    }
}
