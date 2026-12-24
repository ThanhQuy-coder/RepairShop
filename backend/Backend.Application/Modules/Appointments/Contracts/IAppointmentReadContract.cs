namespace RepairShop.Application.Modules.Appointments.Contracts;

public sealed record TimeSlotSummaryDto(
    Guid Id,
    int? DayOfWeek,
    TimeOnly SlotStart,
    TimeOnly SlotEnd,
    int MaxCapacity,
    bool IsActive);

public interface IAppointmentReadContract
{
    Task<List<TimeSlotSummaryDto>> ListTimeSlotsAsync(CancellationToken cancellationToken = default);

    Task<Dictionary<(DateOnly Date, Guid TimeSlotId), int>> CountBookedBatchAsync(
        IReadOnlyCollection<DateOnly> dates, CancellationToken cancellationToken = default);
}
