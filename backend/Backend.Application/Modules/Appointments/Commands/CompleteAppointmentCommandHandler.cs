using MediatR;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Appointments.Contracts.Events;
using RepairShop.Application.Modules.Appointments.Mappings;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Customers.Contracts;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class CompleteAppointmentCommandHandler(
    IAppointmentRepository appointmentRepository,
    ICustomerLookupContract customerRepository,
    IPostCommitEventBuffer postCommitEvents)
    : IRequestHandler<CompleteAppointmentCommand, AppointmentResponse>
{
    public async Task<AppointmentResponse> Handle(CompleteAppointmentCommand request,
         CancellationToken cancellationToken)
    {
        var appointment = await appointmentRepository.GetByIdAsync(request.AppointmentId)
            ?? throw new NotFoundException("Lịch hẹn", request.AppointmentId);

        appointment.MarkComplete();
        appointmentRepository.Update(appointment);

        if (appointment.CustomerId is Guid customerId &&
            await customerRepository.GetUserIdByCustomerIdAsync(customerId, cancellationToken) is Guid userId)
        {
            postCommitEvents.Enqueue(new AppointmentCompletedNotificationEvent(
                appointment.Id, userId, appointment.AppointmentDate));
        }

        await appointmentRepository.SaveChangesAsync();
        return appointment.ToResponse();
    }
}
