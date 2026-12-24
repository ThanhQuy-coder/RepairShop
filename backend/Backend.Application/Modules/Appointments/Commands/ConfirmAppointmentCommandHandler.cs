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

internal sealed class ConfirmAppointmentCommandHandler(
    IAppointmentRepository repo,
    ICustomerLookupContract customerRepo,
    IPostCommitEventBuffer postCommitEvents,
    ICurrentUserService currentUser)
    : IRequestHandler<ConfirmAppointmentCommand, AppointmentResponse>
{
    public async Task<AppointmentResponse> Handle(ConfirmAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await repo.GetByIdAsync(request.Id) ?? throw new NotFoundException("Lịch hẹn", request.Id);

        appointment.Confirm(currentUser.UserId!.Value);
        repo.Update(appointment);

        if (appointment.CustomerId is Guid customerId &&
            await customerRepo.GetUserIdByCustomerIdAsync(customerId, cancellationToken) is Guid userId)
        {
            postCommitEvents.Enqueue(new AppointmentConfirmedNotificationEvent(
                appointment.Id, userId, appointment.AppointmentDate));
        }

        await repo.SaveChangesAsync();
        return appointment.ToResponse();
    }
}
