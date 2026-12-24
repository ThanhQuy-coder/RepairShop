using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Appointments.Mappings;

using RepairShop.Application.Modules.Appointments.Persistence;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class MarkNoShowAppointmentCommandHandler : IRequestHandler<MarkNoShowAppointmentCommand, AppointmentResponse>
{
    private readonly IAppointmentRepository _repo;
    private readonly ICustomerLookupContract _customerRepo;
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public MarkNoShowAppointmentCommandHandler(
        IAppointmentRepository repo,
        ICustomerLookupContract customerRepo,
        INotificationService notificationService,
        ICurrentUserService currentUser)
    {
        _repo = repo;
        _customerRepo = customerRepo;
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    public async Task<AppointmentResponse> Handle(MarkNoShowAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _repo.GetByIdAsync(request.AppointmentId)
            ?? throw new NotFoundException("Lịch hẹn", request.AppointmentId);

        appointment.MarkNoShow();
        _repo.Update(appointment);
        await _repo.SaveChangesAsync();

        if (appointment.CustomerId is not null)
        {
            var customer = await _customerRepo.GetByIdAsync(appointment.CustomerId.Value);
            if (customer?.UserId is not null)
                await _notificationService.CreateAsync(customer.UserId.Value, "AppointmentNoShow",
                    "Bạn đã không đến",
                    $"Lịch hẹn ngày {appointment.AppointmentDate:dd/MM/yyyy} của bạn đã bị đánh dấu là không đến. Vui lòng liên hệ cửa hàng.",
                    "Appointment", appointment.Id);
        }

        return appointment.ToResponse();
    }
}