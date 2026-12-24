using MediatR;
using RepairShop.Application.Modules.Appointments.Commands;
using RepairShop.Application.Modules.Appointments.Contracts;
using RepairShop.Application.Modules.Appointments.Contracts.DTOs;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Appointments.Enums;

namespace RepairShop.Application.Modules.Appointments.Services;

internal sealed class AppointmentContractService(
    IAppointmentRepository appointmentRepository,
    ITimeSlotConfigRepository timeSlotRepository,
    IMediator mediator)
    : IAppointmentBookingContract, IAppointmentReadContract
{
    public Task<bool> HasOpenWarrantyAppointmentAsync(
        Guid parentTicketId, CancellationToken cancellationToken = default) =>
        appointmentRepository.HasOpenWarrantyAppointmentAsync(parentTicketId);

    public Task<AppointmentResponse> CreateAppointmentAsync(
        BookAppointmentRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AppointmentType>(request.Type, true, out var appointmentType))
            throw new DomainException($"Loại lịch hẹn '{request.Type}' không hợp lệ.");

        return mediator.Send(new CreateAppointmentCommand(
            request.FullName,
            request.Phone,
            request.AppointmentDate,
            request.TimeSlotId,
            request.CustomerId,
            request.DeviceType,
            request.Brand,
            request.Model,
            request.IssueDescription,
            request.SerialNumber,
            appointmentType,
            request.ParentTicketId), cancellationToken);
    }

    public async Task<List<TimeSlotSummaryDto>> ListTimeSlotsAsync(
        CancellationToken cancellationToken = default)
    {
        var slots = await timeSlotRepository.ListAsync();
        return slots
            .Select(s => new TimeSlotSummaryDto(s.Id, s.DayOfWeek, s.SlotStart, s.SlotEnd, s.MaxCapacity, s.IsActive))
            .ToList();
    }

    public Task<Dictionary<(DateOnly Date, Guid TimeSlotId), int>> CountBookedBatchAsync(
        IReadOnlyCollection<DateOnly> dates, CancellationToken cancellationToken = default) =>
        appointmentRepository.CountBookedBatchAsync(dates, cancellationToken);
}
