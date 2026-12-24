using RepairShop.Application.Modules.Notifications.Contracts;
namespace RepairShop.Application.Modules.Notifications.Contracts;

/// <summary>
/// Hằng số loại thông báo dùng chung cho giao tiếp thông báo.
/// </summary>
public static class NotificationTypes
{
    public const string AppointmentCreated = "AppointmentCreated";
    public const string AppointmentConfirmed = "AppointmentConfirmed";
    public const string AppointmentRejected = "AppointmentRejected";
    public const string TicketAssigned = "TicketAssigned";
    public const string DiagnosisCompleted = "DiagnosisCompleted";
    public const string QuoteCreated = "QuoteCreated";
    public const string QuoteApproved = "QuoteApproved";
    public const string TicketReadyForPickup = "TicketReadyForPickup";
    public const string WarrantyClaimCreated = "WarrantyClaimCreated";
}
