using MediatR;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Appointments.Contracts.Events;
using RepairShop.Application.Modules.Appointments.Mappings;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class RejectAppointmentCommandHandler(
    IAppointmentRepository repo,
    ICustomerLookupContract customerRepo,
    IPostCommitEventBuffer postCommitEvents,
    ICurrentUserService currentUser)
    : IRequestHandler<RejectAppointmentCommand, AppointmentResponse>
{
    public async Task<AppointmentResponse> Handle(RejectAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await repo.GetByIdAsync(request.Id) ?? throw new NotFoundException("Lịch hẹn", request.Id);
        var rejectionReason = request.RejectionReason ?? throw new DomainException("Lý do từ chối không được để trống.");
        appointment.Reject(currentUser.UserId!.Value, rejectionReason);
        repo.Update(appointment);

        if (appointment.CustomerId is Guid customerId &&
            await customerRepo.GetUserIdByCustomerIdAsync(customerId, cancellationToken) is Guid userId)
        {
            postCommitEvents.Enqueue(new AppointmentRejectedNotificationEvent(
                appointment.Id, userId, appointment.AppointmentDate));
        }

        await repo.SaveChangesAsync();
        return appointment.ToResponse();
    }
}
