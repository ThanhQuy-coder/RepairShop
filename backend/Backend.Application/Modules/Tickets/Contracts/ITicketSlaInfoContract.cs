namespace RepairShop.Application.Modules.Tickets.Contracts;

public sealed record TicketSlaBasicInfoDto(
    Guid TicketId,
    string TicketCode,
    Guid? TechnicianId);

public interface ITicketSlaInfoContract
{
    Task<IReadOnlyDictionary<Guid, TicketSlaBasicInfoDto>> GetBasicInfosByIdsAsync(
        IEnumerable<Guid> ticketIds,
        CancellationToken cancellationToken = default);
}
