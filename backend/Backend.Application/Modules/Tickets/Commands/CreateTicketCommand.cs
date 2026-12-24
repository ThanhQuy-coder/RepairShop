using RepairShop.Application.Modules.Tickets.DTOs;
using MediatR;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record CreateTicketCommand(
    Guid CustomerId,
    Guid DeviceId,
    string IssueDescription,
    string? Notes,
    string? ConditionNotes,
    string? RiskWarning,
    decimal DiagnosticDeposit = 0,
    Guid? ParentTicketId = null) : IRequest<TicketResponse>;