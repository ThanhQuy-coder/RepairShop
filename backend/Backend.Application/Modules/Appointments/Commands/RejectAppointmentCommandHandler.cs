using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Appointments.Mappings;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;

using RepairShop.Application.Modules.Appointments.Persistence;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class RejectAppointmentCommandHandler : IRequestHandler<RejectAppointmentCommand, AppointmentResponse>
{
    private readonly IAppointmentRepository _repo;
    private readonly ICustomerLookupContract _customerRepo;
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public RejectAppointmentCommandHandler(IAppointmentRepository repo, ICustomerLookupContract customerRepo,
        INotificationService notificationService, ICurrentUserService currentUser)
    {
        _repo = repo;
        _customerRepo = customerRepo;
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    public async Task<AppointmentResponse> Handle(RejectAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _repo.GetByIdAsync(request.Id) ?? throw new NotFoundException("Lịch hẹn", request.Id);
        var rejectionReason = request.RejectionReason ?? throw new DomainException("Lý do từ chối không được để trống.");
        appointment.Reject(_currentUser.UserId!.Value, rejectionReason);
        _repo.Update(appointment);
        await _repo.SaveChangesAsync();

        if (appointment.CustomerId is not null)
        {
            var customer = await _customerRepo.GetByIdAsync(appointment.CustomerId.Value);
            if (customer?.UserId is not null)
                await _notificationService.CreateAsync(customer.UserId.Value, NotificationTypes.AppointmentRejected,
                    "Lịch hẹn bị từ chối",
                    $"Lịch hẹn ngày {appointment.AppointmentDate:dd/MM/yyyy} của bạn đã bị từ chối. Vui lòng liên hệ cửa hàng.",
                    "Appointment", appointment.Id);
        }

        return appointment.ToResponse();
    }
}
