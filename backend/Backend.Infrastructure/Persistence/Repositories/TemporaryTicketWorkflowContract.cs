using MediatR;
using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Commands;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Domain.Common;

namespace RepairShop.Infrastructure.Persistence.Repositories;

/// <summary>
/// Adapter tạm thời cung cấp ITicketWorkflowContract cho Quotes, Appointments và Warranty.
/// Sẽ được chuyển chính thức vào TicketsModule tại MIG-09.
/// </summary>
internal sealed class TemporaryTicketWorkflowContract(
    AppDbContext context,
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    IMediator mediator)
    : ITicketWorkflowContract
{
    public Task<TicketQuoteWorkflowContextDto?> GetQuoteWorkflowContextAsync(
        Guid ticketId, CancellationToken cancellationToken = default) =>
        (from t in context.RepairTickets.AsNoTracking()
         join s in context.RepairStatuses.AsNoTracking() on t.StatusId equals s.Id
         join c in context.Customers.AsNoTracking() on t.CustomerId equals c.Id
         join d in context.Devices.AsNoTracking() on t.DeviceId equals d.Id
         where t.Id == ticketId
         select new TicketQuoteWorkflowContextDto(
             t.Id, t.TicketCode, s.Code, t.CustomerId, c.UserId, c.Phone,
             t.ReceptionistId, t.TechnicianId, t.DiagnosisResult, d.DeviceType))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<TicketQuoteWorkflowContextDto?> GetQuoteWorkflowContextByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default) =>
        (from t in context.RepairTickets.AsNoTracking()
         join s in context.RepairStatuses.AsNoTracking() on t.StatusId equals s.Id
         join c in context.Customers.AsNoTracking() on t.CustomerId equals c.Id
         join d in context.Devices.AsNoTracking() on t.DeviceId equals d.Id
         where t.TicketCode == ticketCode
         select new TicketQuoteWorkflowContextDto(
             t.Id, t.TicketCode, s.Code, t.CustomerId, c.UserId, c.Phone,
             t.ReceptionistId, t.TechnicianId, t.DiagnosisResult, d.DeviceType))
        .FirstOrDefaultAsync(cancellationToken);

    public async Task SubmitQuoteAsync(
        Guid ticketId, Guid changedByUserId, string? note = null, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByIdAsync(ticketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", ticketId);
        var waitingApproval = await statusRepository.GetByCodeAsync(RepairStatusCodes.WaitingApproval);
        ticket.SubmitQuote(waitingApproval, changedByUserId, note);
        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await ticketRepository.SaveChangesAsync();
    }

    public async Task ApproveQuoteAsync(
        Guid ticketId, Guid changedByUserId, string? note = null, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByIdAsync(ticketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", ticketId);
        var inRepair = await statusRepository.GetByCodeAsync(RepairStatusCodes.InRepair);
        ticket.ApproveQuote(inRepair, changedByUserId, note);
        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await ticketRepository.SaveChangesAsync();
    }

    public async Task RejectQuoteAsync(
        Guid ticketId, Guid changedByUserId, string reason, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByIdAsync(ticketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", ticketId);
        var closed = await statusRepository.GetByCodeAsync(RepairStatusCodes.ClosedRejected);
        ticket.RejectQuote(closed, changedByUserId, reason);
        ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        await ticketRepository.SaveChangesAsync();
    }

    public Task<TicketWarrantyContextDto?> GetWarrantyContextAsync(
        Guid ticketId, CancellationToken cancellationToken = default) =>
        (from t in context.RepairTickets.AsNoTracking()
         join s in context.RepairStatuses.AsNoTracking() on t.StatusId equals s.Id
         join c in context.Customers.AsNoTracking() on t.CustomerId equals c.Id
         join d in context.Devices.AsNoTracking() on t.DeviceId equals d.Id
         where t.Id == ticketId
         select new TicketWarrantyContextDto(
             t.Id, t.TicketCode, s.Code, t.CustomerId, c.UserId, t.DeviceId, t.DeliveredAt,
             d.DeviceType.ToString(), d.Brand, d.Model, d.SerialNumber))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasWarrantyChildTicketAsync(
        Guid parentTicketId, CancellationToken cancellationToken = default) =>
        context.RepairTickets.AsNoTracking()
            .AnyAsync(t => t.ParentTicketId == parentTicketId, cancellationToken);

    public Task<TicketResponse> CreateTicketFromAppointmentAsync(
        CreateTicketFromAppointmentRequest request, CancellationToken cancellationToken = default) =>
        mediator.Send(new CreateTicketCommand(
            request.CustomerId, request.DeviceId, request.IssueDescription,
            Notes: null, ConditionNotes: null, RiskWarning: null, DiagnosticDeposit: 0,
            ParentTicketId: request.ParentTicketId), cancellationToken);
}
