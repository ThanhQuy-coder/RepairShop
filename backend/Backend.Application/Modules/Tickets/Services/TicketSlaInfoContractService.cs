using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Services;

internal sealed class TicketSlaInfoContractService(IRepairTicketRepository ticketRepository)
    : ITicketSlaInfoContract
{
    public async Task<IReadOnlyDictionary<Guid, TicketSlaBasicInfoDto>> GetBasicInfosByIdsAsync(
        IEnumerable<Guid> ticketIds,
        CancellationToken cancellationToken = default)
    {
        var tickets = await ticketRepository.GetByIdsAsync(ticketIds, cancellationToken);
        return tickets.ToDictionary(
            t => t.Id,
            t => new TicketSlaBasicInfoDto(t.Id, t.TicketCode, t.TechnicianId));
    }
}
