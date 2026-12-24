using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Appointments.Entities;

namespace RepairShop.Infrastructure.Modules.Appointments.Persistence;

internal interface IAppointmentsDbContext
{
    DbSet<Appointment> Appointments { get; }
    DbSet<TimeSlotConfig> TimeSlotConfigs { get; }
    Task AcquireConversionLockAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task AcquireSlotLockAsync(DateOnly date, Guid timeSlotId, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
