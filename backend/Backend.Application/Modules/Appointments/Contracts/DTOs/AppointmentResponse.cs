namespace RepairShop.Application.Modules.Appointments.Contracts.DTOs;

public record AppointmentResponse(
    Guid Id,
    Guid? CustomerId,
    Guid? ConfirmedByUserId,
    Guid? HandledByUserId,
    string FullName,
    string Phone,
    DateOnly AppointmentDate,
    Guid TimeSlotId,
    string Status,
    string Type,
    Guid? ParentTicketId,
    DateTime CreatedAt,
    string? LookupToken = null);
