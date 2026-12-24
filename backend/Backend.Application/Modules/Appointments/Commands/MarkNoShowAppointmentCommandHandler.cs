using MediatR;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Appointments.Contracts.Events;
using RepairShop.Application.Modules.Appointments.Mappings;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Customers.Contracts;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class MarkNoShowAppointmentCommandHandler(
    IAppointmentRepository repo,
    ICustomerLookupContract customerRepo,
    IPostCommitEventBuffer postCommitEvents,
    ICurrentUserService currentUser)
    : IRequestHandler<MarkNoShowAppointmentCommand, AppointmentResponse>
{
    public async Task<AppointmentResponse> Handle(MarkNoShowAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await repo.GetByIdAsync(request.AppointmentId)
            ?? throw new NotFoundException("Lịch hẹn", request.AppointmentId);

        _ = currentUser;
        appointment.MarkNoShow();
        repo.Update(appointment);

        if (appointment.CustomerId is Guid customerId &&
            await customerRepo.GetUserIdByCustomerIdAsync(customerId, cancellationToken) is Guid userId)
        {
            postCommitEvents.Enqueue(new AppointmentNoShowNotificationEvent(
                appointment.Id, userId, appointment.AppointmentDate));
        }

        await repo.SaveChangesAsync();
        return appointment.ToResponse();
    }
}
