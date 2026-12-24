using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Domain.Modules.Appointments.Entities;

namespace RepairShop.Infrastructure.Modules.Appointments.Persistence;

internal sealed class TimeSlotConfigRepository(IAppointmentsDbContext context) : ITimeSlotConfigRepository
{
    public Task<TimeSlotConfig?> GetByIdAsync(Guid id) =>
        context.TimeSlotConfigs.FirstOrDefaultAsync(t => t.Id == id);

    public Task<List<TimeSlotConfig>> ListAsync() =>
        context.TimeSlotConfigs.OrderBy(t => t.SlotStart).ToListAsync();

    public async Task AddAsync(TimeSlotConfig slot) =>
        await context.TimeSlotConfigs.AddAsync(slot);

    public void Update(TimeSlotConfig slot) => context.TimeSlotConfigs.Update(slot);

    public void Remove(TimeSlotConfig slot) => context.TimeSlotConfigs.Remove(slot);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
