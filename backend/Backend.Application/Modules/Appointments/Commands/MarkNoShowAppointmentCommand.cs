using MediatR;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;

namespace RepairShop.Application.Modules.Appointments.Commands;

public record MarkNoShowAppointmentCommand(Guid AppointmentId) : IRequest<AppointmentResponse>;