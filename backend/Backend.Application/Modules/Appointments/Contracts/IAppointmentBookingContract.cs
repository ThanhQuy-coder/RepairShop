using RepairShop.Application.Modules.Appointments.Contracts.DTOs;

namespace RepairShop.Application.Modules.Appointments.Contracts;

public sealed record BookAppointmentRequest(
    string FullName,
    string Phone,
    DateOnly AppointmentDate,
    Guid TimeSlotId,
    Guid? CustomerId,
    string? DeviceType,
    string? Brand,
    string? Model,
    string? IssueDescription,
    string? SerialNumber,
    string Type,
    Guid? ParentTicketId);

public interface IAppointmentBookingContract
{
    Task<bool> HasOpenWarrantyAppointmentAsync(
        Guid parentTicketId, CancellationToken cancellationToken = default);

    Task<AppointmentResponse> CreateAppointmentAsync(
        BookAppointmentRequest request, CancellationToken cancellationToken = default);
}
