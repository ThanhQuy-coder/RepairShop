using MediatR;
using RepairShop.Application.Modules.Appointments.DTOs;

namespace RepairShop.Application.Modules.Appointments.Commands;

public record class ArriveAppointmentCommand(Guid AppointmentId) 
    : IRequest<AppointmentResponse>;