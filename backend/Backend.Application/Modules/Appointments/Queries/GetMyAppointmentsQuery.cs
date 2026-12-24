using MediatR;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;

namespace RepairShop.Application.Modules.Appointments.Queries;

public record GetMyAppointmentsQuery : IRequest<List<AppointmentResponse>>;
