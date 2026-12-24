using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Appointments.Persistence;

namespace RepairShop.Application.Modules.Appointments.Commands;

public sealed record RunAppointmentNoShowCycleCommand(int GraceMinutes = 15) : IRequest<int>;

internal sealed class RunAppointmentNoShowCycleCommandHandler(
    IAppointmentRepository appointmentRepository,
    IBusinessClock clock,
    ILogger<RunAppointmentNoShowCycleCommandHandler> logger)
    : IRequestHandler<RunAppointmentNoShowCycleCommand, int>
{
    public async Task<int> Handle(
        RunAppointmentNoShowCycleCommand request, CancellationToken cancellationToken)
    {
        var cutoff = clock.Now.DateTime.AddMinutes(-request.GraceMinutes);
        var due = await appointmentRepository.GetDueForNoShowAsync(cutoff, 500, cancellationToken);

        foreach (var appointment in due)
            appointment.MarkNoShow();

        if (due.Count > 0)
            await appointmentRepository.SaveChangesAsync();

        logger.LogInformation("Appointment No-Show worker processed {Count} records.", due.Count);
        return due.Count;
    }
}
