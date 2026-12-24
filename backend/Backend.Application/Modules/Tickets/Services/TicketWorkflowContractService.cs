using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Tickets.Commands;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;

namespace RepairShop.Application.Modules.Tickets.Services;

internal sealed class TicketWorkflowContractService(
    IRepairTicketRepository ticketRepository,
    IRepairStatusRepository statusRepository,
    ICustomerLookupContract customerLookup,
    IDeviceLookupContract deviceLookup,
    IMediator mediator)
    : ITicketWorkflowContract
{
    public async Task<TicketQuoteWorkflowContextDto?> GetQuoteWorkflowContextAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByIdForQueryAsync(ticketId);
        if (ticket is null) return null;

        var customer = await customerLookup.GetByIdAsync(ticket.CustomerId, cancellationToken);
        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);

        return new TicketQuoteWorkflowContextDto(
            ticket.Id, ticket.TicketCode, ticket.Status.Code,
            ticket.CustomerId, customer?.UserId, customer?.Phone ?? string.Empty,
            ticket.ReceptionistId, ticket.TechnicianId, ticket.DiagnosisResult,
            device?.DeviceType ?? DeviceType.Phone);
    }

    public async Task<TicketQuoteWorkflowContextDto?> GetQuoteWorkflowContextByCodeAsync(
        string ticketCode, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByTicketCodeAsync(ticketCode, cancellationToken);
        if (ticket is null) return null;

        var customer = await customerLookup.GetByIdAsync(ticket.CustomerId, cancellationToken);
        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);

        return new TicketQuoteWorkflowContextDto(
            ticket.Id, ticket.TicketCode, ticket.Status.Code,
            ticket.CustomerId, customer?.UserId, customer?.Phone ?? string.Empty,
            ticket.ReceptionistId, ticket.TechnicianId, ticket.DiagnosisResult,
            device?.DeviceType ?? DeviceType.Phone);
    }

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

    public async Task<TicketWarrantyContextDto?> GetWarrantyContextAsync(
        Guid ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByIdForQueryAsync(ticketId);
        if (ticket is null) return null;

        var customer = await customerLookup.GetByIdAsync(ticket.CustomerId, cancellationToken);
        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);

        return new TicketWarrantyContextDto(
            ticket.Id, ticket.TicketCode, ticket.Status.Code,
            ticket.CustomerId, customer?.UserId, ticket.DeviceId, ticket.DeliveredAt,
            device?.DeviceType.ToString() ?? nameof(DeviceType.Phone),
            device?.Brand ?? string.Empty,
            device?.Model ?? string.Empty,
            device?.SerialNumber);
    }

    public async Task<bool> HasWarrantyChildTicketAsync(
        Guid parentTicketId, CancellationToken cancellationToken = default)
    {
        var child = await ticketRepository.GetWarrantyChildByParentTicketIdAsync(parentTicketId);
        return child is not null;
    }

    public Task<TicketResponse> CreateTicketFromAppointmentAsync(
        CreateTicketFromAppointmentRequest request, CancellationToken cancellationToken = default) =>
        mediator.Send(new CreateTicketCommand(
            request.CustomerId, request.DeviceId, request.IssueDescription,
            Notes: null, ConditionNotes: null, RiskWarning: null, DiagnosticDeposit: 0,
            ParentTicketId: request.ParentTicketId), cancellationToken);
}
