using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Modules.Appointments.Commands;

namespace RepairShop.Infrastructure.Modules.Appointments.Workers;

internal sealed class AppointmentNoShowWorker(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    ILogger<AppointmentNoShowWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                var grace = configuration.GetValue("Appointment:NoShowGraceMinutes", 15);
                await mediator.Send(new RunAppointmentNoShowCycleCommand(grace), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Appointment No-Show worker cycle failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
