using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Contracts;

public sealed record TicketQuoteWorkflowContextDto(
    Guid TicketId,
    string TicketCode,
    string StatusCode,
    Guid CustomerId,
    Guid? CustomerUserId,
    string CustomerPhone,
    Guid ReceptionistId,
    Guid? TechnicianId,
    string? DiagnosisResult,
    RepairShop.Domain.Common.Enums.DeviceType DeviceType);

public sealed record TicketWarrantyContextDto(
    Guid TicketId,
    string TicketCode,
    string StatusCode,
    Guid CustomerId,
    Guid? CustomerUserId,
    Guid DeviceId,
    DateTime? DeliveredAt,
    string DeviceType,
    string DeviceBrand,
    string DeviceModel,
    string? DeviceSerialNumber);

public sealed record CreateTicketFromAppointmentRequest(
    Guid CustomerId,
    Guid DeviceId,
    string IssueDescription,
    Guid? ParentTicketId);

public interface ITicketWorkflowContract
{
    Task<TicketQuoteWorkflowContextDto?> GetQuoteWorkflowContextAsync(
        Guid ticketId, CancellationToken cancellationToken = default);

    Task<TicketQuoteWorkflowContextDto?> GetQuoteWorkflowContextByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default);

    Task SubmitQuoteAsync(
        Guid ticketId, Guid changedByUserId, string? note = null,
        CancellationToken cancellationToken = default);

    Task ApproveQuoteAsync(
        Guid ticketId, Guid changedByUserId, string? note = null,
        CancellationToken cancellationToken = default);

    Task RejectQuoteAsync(
        Guid ticketId, Guid changedByUserId, string reason,
        CancellationToken cancellationToken = default);

    Task<TicketWarrantyContextDto?> GetWarrantyContextAsync(
        Guid ticketId, CancellationToken cancellationToken = default);

    Task<bool> HasWarrantyChildTicketAsync(
        Guid parentTicketId, CancellationToken cancellationToken = default);

    Task<TicketResponse> CreateTicketFromAppointmentAsync(
        CreateTicketFromAppointmentRequest request, CancellationToken cancellationToken = default);
}
