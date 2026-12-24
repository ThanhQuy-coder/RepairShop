using Microsoft.Extensions.DependencyInjection;
using RepairShop.Application.Modules.Appointments.Contracts;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Appointments.Services;
using RepairShop.Infrastructure.Modules.Appointments.Persistence;
using RepairShop.Infrastructure.Modules.Appointments.Workers;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.Infrastructure.Modules.Appointments;

public static class AppointmentsModule
{
    public static IServiceCollection AddAppointmentsModule(this IServiceCollection services)
    {
        services.AddScoped<IAppointmentsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<ITimeSlotConfigRepository, TimeSlotConfigRepository>();
        services.AddScoped<AppointmentContractService>();
        services.AddScoped<IAppointmentBookingContract>(sp => sp.GetRequiredService<AppointmentContractService>());
        services.AddScoped<IAppointmentReadContract>(sp => sp.GetRequiredService<AppointmentContractService>());
        services.AddHostedService<AppointmentNoShowWorker>();
        return services;
    }
}
