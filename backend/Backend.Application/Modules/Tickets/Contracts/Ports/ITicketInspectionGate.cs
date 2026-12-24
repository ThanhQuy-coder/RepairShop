namespace RepairShop.Application.Modules.Tickets.Contracts.Ports;

public interface ITicketInspectionGate
{
    Task EnsureInspectionsCompleteAsync(Guid ticketId, CancellationToken cancellationToken = default);
}
