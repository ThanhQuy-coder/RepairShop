using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Modules.SLA.Commands;

namespace RepairShop.Infrastructure.Modules.SLA.Workers;

internal sealed class SlaMonitoringWorker(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    ILogger<SlaMonitoringWorker> logger)
    : BackgroundService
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
                var dueSoonThresholdPercent = configuration.GetValue(
                    "Sla:DueSoonThresholdPercent", 20d);

                await mediator.Send(
                    new RunSlaMonitoringCycleCommand(dueSoonThresholdPercent),
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "SLA monitoring cycle failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
