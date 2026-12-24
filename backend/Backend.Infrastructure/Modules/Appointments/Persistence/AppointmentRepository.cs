using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Appointments.DTOs;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Domain.Modules.Appointments.Entities;
using RepairShop.Domain.Modules.Appointments.Enums;

namespace RepairShop.Infrastructure.Modules.Appointments.Persistence;

internal sealed class AppointmentRepository(IAppointmentsDbContext context) : IAppointmentRepository
{
    public Task<Appointment?> GetByIdAsync(Guid id) =>
        context.Appointments.FirstOrDefaultAsync(a => a.Id == id);

    public Task AcquireConversionLockAsync(Guid appointmentId, CancellationToken cancellationToken) =>
        context.AcquireConversionLockAsync(appointmentId, cancellationToken);

    public Task<bool> HasOpenWarrantyAppointmentAsync(Guid parentTicketId) =>
        context.Appointments.AnyAsync(a => a.ParentTicketId == parentTicketId &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed ||
             a.Status == AppointmentStatus.Arrived));

    public Task<AppointmentDetailResponse?> GetDetailByIdAsync(Guid id) =>
        (from a in context.Appointments
         join ts in context.TimeSlotConfigs on a.TimeSlotId equals ts.Id
         where a.Id == id
         select new AppointmentDetailResponse(
             a.Id, a.FullName, a.Phone, a.DeviceType, a.Brand, a.Model, a.SerialNumber,
             a.IssueDescription, a.AppointmentDate, a.TimeSlotId, ts.SlotStart, ts.SlotEnd,
             a.Status.ToString(), a.RejectionReason, a.CreatedAt, a.Type.ToString(), a.ParentTicketId))
        .FirstOrDefaultAsync();

    public Task<AppointmentDetailResponse?> GetByLookupAsync(string lookupTokenHash, string phone) =>
        (from a in context.Appointments
         join ts in context.TimeSlotConfigs on a.TimeSlotId equals ts.Id
         where a.LookupTokenHash == lookupTokenHash && a.Phone == phone
         select new AppointmentDetailResponse(
             a.Id, a.FullName, a.Phone, a.DeviceType, a.Brand, a.Model, a.SerialNumber,
             a.IssueDescription, a.AppointmentDate, a.TimeSlotId, ts.SlotStart, ts.SlotEnd,
             a.Status.ToString(), a.RejectionReason, a.CreatedAt, a.Type.ToString(), a.ParentTicketId))
        .FirstOrDefaultAsync();

    public Task<List<Appointment>> GetForStaffAsync() =>
        context.Appointments
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();

    public Task<List<Appointment>> GetByCustomerIdAsync(Guid customerId) =>
        context.Appointments.Where(a => a.CustomerId == customerId)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();

    public Task<List<Appointment>> GetByPhoneAsync(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Số điện thoại không được hợp lệ.", nameof(phone));

        return context.Appointments
            .Where(a => a.Phone == phone)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public Task<List<Appointment>> GetDueForNoShowAsync(
        DateTime cutoff, int batchSize, CancellationToken cancellationToken = default) =>
        (from appointment in context.Appointments
         join slot in context.TimeSlotConfigs on appointment.TimeSlotId equals slot.Id
         where (appointment.Status == AppointmentStatus.Pending ||
                appointment.Status == AppointmentStatus.Confirmed) &&
               appointment.AppointmentDate.ToDateTime(slot.SlotEnd) <= cutoff
         select appointment)
        .Take(batchSize)
        .ToListAsync(cancellationToken);

    public Task<int> CountBookedAsync(DateOnly date, Guid timeSlotId) =>
        context.Appointments.CountAsync(a =>
            a.AppointmentDate == date && a.TimeSlotId == timeSlotId &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));

    public async Task<Dictionary<(DateOnly Date, Guid TimeSlotId), int>> CountBookedBatchAsync(
        IReadOnlyCollection<DateOnly> dates, CancellationToken cancellationToken = default)
    {
        if (dates.Count == 0)
            return [];

        var grouped = await context.Appointments
            .AsNoTracking()
            .Where(a => dates.Contains(a.AppointmentDate) &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed))
            .GroupBy(a => new { a.AppointmentDate, a.TimeSlotId })
            .Select(g => new { g.Key.AppointmentDate, g.Key.TimeSlotId, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return grouped.ToDictionary(x => (x.AppointmentDate, x.TimeSlotId), x => x.Count);
    }

    public async Task AddAsync(Appointment appointment) =>
        await context.Appointments.AddAsync(appointment);

    public void Update(Appointment appointment) => context.Appointments.Update(appointment);

    public Task SaveChangesAsync() => context.SaveChangesAsync();

    public Task AcquireSlotLockAsync(DateOnly date, Guid timeSlotId, CancellationToken cancellationToken) =>
        context.AcquireSlotLockAsync(date, timeSlotId, cancellationToken);

    public async Task<int> UpdateCustomerIdAsync(
        string phone, Guid customerId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Số điện thoại không được hợp lệ.", nameof(phone));

        try
        {
            return await context.Appointments
                .Where(a => a.Phone == phone && a.CustomerId == null)
                .ExecuteUpdateAsync(
                    a => a.SetProperty(x => x.CustomerId, customerId),
                    cancellationToken);
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Thao tác cập nhật CustomerId bị timeout do hệ thống đang quá tải.", ex);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Xảy ra lỗi kết nối hoặc xung đột dữ liệu khi cập nhật CustomerId.", ex);
        }
        catch (Exception ex)
        {
            throw new ApplicationException("Sự cố hệ thống không xác định trong quá trình cập nhật CustomerId.", ex);
        }
    }
}
