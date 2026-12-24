using MediatR;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;

namespace RepairShop.Application.Modules.Appointments.Commands;

public record CompleteAppointmentCommand(Guid AppointmentId)
    : IRequest<AppointmentResponse>;