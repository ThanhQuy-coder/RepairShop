using MediatR;
using RepairShop.Application.Modules.Appointments.Contracts.Events;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Application.Modules.Quotes.Contracts.Events;
using RepairShop.Application.Modules.SLA.Contracts.Events;
using RepairShop.Application.Modules.Tickets.Contracts.Events;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Notifications.EventHandlers;

internal sealed class TicketAssignedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<TicketAssignedNotificationEvent>
{
    public Task Handle(TicketAssignedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.TechnicianUserId,
            NotificationTypes.TicketAssigned,
            "Bạn được phân công phiếu mới",
            $"Phiếu {notification.TicketCode} vừa được phân công cho bạn.",
            "Ticket",
            notification.TicketId);
}

internal sealed class TicketDiagnosisSubmittedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<TicketDiagnosisSubmittedNotificationEvent>
{
    public Task Handle(TicketDiagnosisSubmittedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.ReceptionistUserId,
            NotificationTypes.DiagnosisCompleted,
            "Kỹ thuật viên đã hoàn tất chẩn đoán",
            $"Phiếu {notification.TicketCode} đã có kết quả chẩn đoán, vui lòng kiểm tra và lập báo giá.",
            "Ticket",
            notification.TicketId);
}

internal sealed class TicketReadyForPickupNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<TicketReadyForPickupNotificationEvent>
{
    public Task Handle(TicketReadyForPickupNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            NotificationTypes.TicketReadyForPickup,
            "Thiết bị đã sẵn sàng bàn giao",
            $"Phiếu {notification.TicketCode} đã kiểm thử xong, mời bạn đến cửa hàng nhận máy.",
            "Ticket",
            notification.TicketId);
}

internal sealed class TicketDeliveredNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<TicketDeliveredNotificationEvent>
{
    public Task Handle(TicketDeliveredNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            "TicketDelivered",
            "Đã bàn giao thiết bị",
            $"Phiếu {notification.TicketCode} đã được bàn giao. Cảm ơn bạn đã sử dụng dịch vụ!",
            "Ticket",
            notification.TicketId);
}

internal sealed class QuoteCreatedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<QuoteCreatedNotificationEvent>
{
    public Task Handle(QuoteCreatedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            NotificationTypes.QuoteCreated,
            "Báo giá mới cần xác nhận",
            $"Phiếu {notification.TicketCode} đã có báo giá {notification.TotalAmount:N0}đ, vui lòng xem và phản hồi.",
            "Ticket",
            notification.TicketId);
}

internal sealed class QuoteApprovedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<QuoteApprovedNotificationEvent>
{
    public Task Handle(QuoteApprovedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.TechnicianUserId,
            NotificationTypes.QuoteApproved,
            "Khách hàng đã chấp nhận báo giá",
            $"Phiếu {notification.TicketCode} đã được khách hàng chấp nhận, bạn có thể bắt đầu sửa chữa.",
            "Ticket",
            notification.TicketId);
}

internal sealed class AppointmentCreatedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<AppointmentCreatedNotificationEvent>
{
    public Task Handle(AppointmentCreatedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateForRoleAsync(
            Roles.Receptionist,
            NotificationTypes.AppointmentCreated,
            "Lịch hẹn mới",
            $"{notification.CustomerFullName} vừa đặt lịch ngày {notification.AppointmentDate:dd/MM/yyyy}.",
            "Appointment",
            notification.AppointmentId);
}

internal sealed class AppointmentConfirmedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<AppointmentConfirmedNotificationEvent>
{
    public Task Handle(AppointmentConfirmedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            NotificationTypes.AppointmentConfirmed,
            "Lịch hẹn đã được xác nhận",
            $"Lịch hẹn ngày {notification.AppointmentDate:dd/MM/yyyy} của bạn đã được cửa hàng xác nhận.",
            "Appointment",
            notification.AppointmentId);
}

internal sealed class AppointmentRejectedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<AppointmentRejectedNotificationEvent>
{
    public Task Handle(AppointmentRejectedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            NotificationTypes.AppointmentRejected,
            "Lịch hẹn bị từ chối",
            $"Lịch hẹn ngày {notification.AppointmentDate:dd/MM/yyyy} của bạn đã bị từ chối. Vui lòng liên hệ cửa hàng.",
            "Appointment",
            notification.AppointmentId);
}

internal sealed class AppointmentCompletedNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<AppointmentCompletedNotificationEvent>
{
    public Task Handle(AppointmentCompletedNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            "AppointmentCompleted",
            "Lịch hẹn đã hoàn tất",
            $"Lịch hẹn của bạn vào ngày {notification.AppointmentDate:dd/MM/yyyy} đã được hoàn tất.",
            "Appointment",
            notification.AppointmentId);
}

internal sealed class AppointmentNoShowNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<AppointmentNoShowNotificationEvent>
{
    public Task Handle(AppointmentNoShowNotificationEvent notification, CancellationToken cancellationToken) =>
        notifications.CreateAsync(
            notification.CustomerUserId,
            "AppointmentNoShow",
            "Bạn đã không đến",
            $"Lịch hẹn ngày {notification.AppointmentDate:dd/MM/yyyy} của bạn đã bị đánh dấu là không đến. Vui lòng liên hệ cửa hàng.",
            "Appointment",
            notification.AppointmentId);
}

internal sealed class SlaOverdueNotificationEventHandler(INotificationService notifications)
    : INotificationHandler<SlaOverdueNotificationEvent>
{
    public async Task Handle(SlaOverdueNotificationEvent notification, CancellationToken cancellationToken)
    {
        const string type = "SLA_OVERDUE";
        var title = $"Phiếu {notification.TicketCode} đã quá hạn SLA";
        var message = $"Phiếu sửa chữa {notification.TicketCode} đã vượt thời hạn xử lý SLA.";

        await notifications.CreateForRoleAsync(
            Roles.Admin, type, title, message, "RepairTicket", notification.TicketId);
        await notifications.CreateForRoleAsync(
            Roles.Receptionist, type, title, message, "RepairTicket", notification.TicketId);

        if (notification.TechnicianUserId is Guid technicianId)
            await notifications.CreateAsync(
                technicianId, type, title, message, "RepairTicket", notification.TicketId);
    }
}
