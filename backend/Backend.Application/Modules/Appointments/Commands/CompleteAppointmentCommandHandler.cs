using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Appointments.Mappings;
using RepairShop.Domain.Modules.Appointments.Entities;

using RepairShop.Application.Modules.Appointments.Persistence;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class CompleteAppointmentCommandHandler
    : IRequestHandler<CompleteAppointmentCommand, AppointmentResponse>
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly ICustomerLookupContract _customerRepository;
    private readonly INotificationService _notificationService;

    public CompleteAppointmentCommandHandler(IAppointmentRepository appointmentRepository,
        ICustomerLookupContract customerRepository,
        INotificationService notificationService)
    {
        _appointmentRepository = appointmentRepository;
        _customerRepository = customerRepository;
        _notificationService = notificationService;
    }


    public async Task<AppointmentResponse> Handle(CompleteAppointmentCommand request,
         CancellationToken cancellationToken)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(request.AppointmentId)
            ?? throw new NotFoundException("Lịch hẹn", request.AppointmentId);

        if (appointment == null)
        {
            throw new NotFoundException($"Appointment with ID {request.AppointmentId} not found.",
                request.AppointmentId);
        }

        appointment.MarkComplete();
        _appointmentRepository.Update(appointment);

        await _appointmentRepository.SaveChangesAsync();

        if (appointment.CustomerId is Guid customerId &&
            await _customerRepository.GetUserIdByCustomerIdAsync(customerId, cancellationToken)
                is Guid userId)
        {
            await _notificationService.CreateAsync(userId, "AppointmentCompleted",
                "Lịch hẹn đã hoàn tất",
                $"Lịch hẹn của bạn vào ngày {appointment.AppointmentDate:dd/MM/yyyy} đã được hoàn tất.",
                "Appointment", appointment.Id);
        }

        return appointment.ToResponse();
    }
}