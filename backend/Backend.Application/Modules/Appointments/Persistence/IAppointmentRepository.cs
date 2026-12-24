using RepairShop.Application.Modules.Appointments.DTOs;
using RepairShop.Domain.Modules.Appointments.Entities;

namespace RepairShop.Application.Modules.Appointments.Persistence;

internal interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(Guid id);
    Task AcquireConversionLockAsync(Guid appointmentId, CancellationToken cancellationToken);
    Task<bool> HasOpenWarrantyAppointmentAsync(Guid parentTicketId);
    Task<AppointmentDetailResponse?> GetDetailByIdAsync(Guid id);
    Task<AppointmentDetailResponse?> GetByLookupAsync(string lookupTokenHash, string phone);
    Task<List<Appointment>> GetForStaffAsync();
    Task<List<Appointment>> GetByCustomerIdAsync(Guid customerId);
    Task<List<Appointment>> GetByPhoneAsync(string phone);
    Task<List<Appointment>> GetDueForNoShowAsync(DateTime cutoff, int batchSize, CancellationToken cancellationToken = default);
    Task<int> CountBookedAsync(DateOnly date, Guid timeSlotId);
    Task<Dictionary<(DateOnly Date, Guid TimeSlotId), int>> CountBookedBatchAsync(
        IReadOnlyCollection<DateOnly> dates,
        CancellationToken cancellationToken = default) => Task.FromResult(new Dictionary<(DateOnly Date, Guid TimeSlotId), int>());
    Task AddAsync(Appointment appointment);
    void Update(Appointment appointment);
    Task<int> UpdateCustomerIdAsync(string phone, Guid customerId,
        CancellationToken cancellationToken = default);
    Task SaveChangesAsync();
    Task AcquireSlotLockAsync(DateOnly date, Guid timeSlotId, CancellationToken cancellationToken);
}
