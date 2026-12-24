using MediatR;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;

namespace RepairShop.Application.Modules.Warranty.Commands;

public record CreateWarrantyClaimCommand(
    Guid ParentTicketId, string IssueReported, DateOnly AppointmentDate, Guid TimeSlotId)
    : IRequest<AppointmentResponse>;
