namespace RepairShop.Application.Modules.Appointments.DTOs;

public sealed record AppointmentDetailResponse(
    Guid Id,
    string FullName,
    string Phone,
    string? DeviceType,
    string? Brand,
    string? Model,
    string? SerialNumber,
    string? IssueDescription,
    DateOnly AppointmentDate,
    Guid TimeSlotId,
    TimeOnly SlotStart,
    TimeOnly SlotEnd,
    string Status,
    string? RejectionReason,
    DateTime CreatedAt,
    string Type = "Repair",
    Guid? ParentTicketId = null);
