using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Customers.Contracts.Events;

using RepairShop.Application.Modules.Appointments.Persistence;

namespace RepairShop.Application.Modules.Appointments.EventHandlers;

internal sealed class CustomerCreatedEventHandler(
    IAppointmentRepository appointmentRepository,
    ILogger<CustomerCreatedEventHandler> logger)
    : INotificationHandler<CustomerCreatedIntegrationEvent>
{
    public async Task Handle(CustomerCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var updated = await appointmentRepository.UpdateCustomerIdAsync(notification.Phone, notification.CustomerId);
        if (updated > 0)
        {
            logger.LogInformation("Cập nhật {Count} cuộc hẹn với số điện thoại {Phone} sang CustomerId: {CustomerId}",
                updated, notification.Phone, notification.CustomerId);
        }
        else
        {
            logger.LogInformation("Không tìm thấy cuộc hẹn nào với số điện thoại {Phone} để cập nhật sang CustomerId: {CustomerId}",
                notification.Phone, notification.CustomerId);
        }
    }
}
