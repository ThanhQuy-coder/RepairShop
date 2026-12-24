using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Appointments.Commands;
using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Domain.Common;
using RepairShop.Domain.Modules.Appointments.Entities;
using RepairShop.Application.Modules.Appointments.Mappings;

using RepairShop.Application.Modules.Appointments.Persistence;

namespace RepairShop.Application.Modules.Appointments.Commands;

internal sealed class ConfirmAppointmentCommandHandler : IRequestHandler<ConfirmAppointmentCommand, AppointmentResponse>
{
    private readonly IAppointmentRepository _repo;
    private readonly ICustomerLookupContract _customerRepo;
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public ConfirmAppointmentCommandHandler(IAppointmentRepository repo, ICustomerLookupContract customerRepo,
        INotificationService notificationService, ICurrentUserService currentUser)
    {
        _repo = repo;
        _customerRepo = customerRepo;
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    public async Task<AppointmentResponse> Handle(ConfirmAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _repo.GetByIdAsync(request.Id) ?? throw new NotFoundException("Lịch hẹn", request.Id);

        appointment.Confirm(_currentUser.UserId!.Value);
        _repo.Update(appointment);
        await _repo.SaveChangesAsync();

        await NotifyCustomerIfLinked(appointment.CustomerId,
            NotificationTypes.AppointmentConfirmed, "Lịch hẹn đã được xác nhận",
            $"Lịch hẹn ngày {appointment.AppointmentDate:dd/MM/yyyy} của bạn đã được cửa hàng xác nhận.", appointment.Id);
        return appointment.ToResponse();
    }

    private async Task NotifyCustomerIfLinked(Guid? customerId, string type, string title, string message, Guid relatedId)
    {
        if (customerId is null) return; // khách vãng lai, không có tài khoản để thông báo trong hệ thống

        var customer = await _customerRepo.GetByIdAsync(customerId.Value);
        if (customer?.UserId is null) return; // Customer tồn tại nhưng chưa từng liên kết User

        await _notificationService.CreateAsync(customer.UserId.Value, type, title, message, "Appointment", relatedId);
    }
}
