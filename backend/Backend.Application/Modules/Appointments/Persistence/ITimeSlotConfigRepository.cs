using RepairShop.Domain.Modules.Appointments.Entities;

namespace RepairShop.Application.Modules.Appointments.Persistence;

internal interface ITimeSlotConfigRepository
{
    Task<TimeSlotConfig?> GetByIdAsync(Guid id);
    Task<List<TimeSlotConfig>> ListAsync();
    Task AddAsync(TimeSlotConfig slot);
    void Update(TimeSlotConfig slot);
    void Remove(TimeSlotConfig slot);
    Task SaveChangesAsync();
}
