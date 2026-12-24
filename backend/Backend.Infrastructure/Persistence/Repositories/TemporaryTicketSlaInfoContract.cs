using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Tickets.Contracts;

namespace RepairShop.Infrastructure.Persistence.Repositories;

/// <summary>
/// Adapter tạm thời cung cấp thông tin cơ bản của phiếu sửa chữa cho SLA monitoring (chuyển sang TicketsModule ở MIG-09).
/// </summary>
internal sealed class TemporaryTicketSlaInfoContract(AppDbContext context) : ITicketSlaInfoContract
{
    public async Task<IReadOnlyDictionary<Guid, TicketSlaBasicInfoDto>> GetBasicInfosByIdsAsync(
        IEnumerable<Guid> ticketIds,
        CancellationToken cancellationToken = default)
    {
        var idList = ticketIds.Distinct().ToList();
        if (idList.Count == 0)
            return new Dictionary<Guid, TicketSlaBasicInfoDto>();

        var rows = await context.RepairTickets
            .AsNoTracking()
            .Where(t => idList.Contains(t.Id))
            .Select(t => new TicketSlaBasicInfoDto(t.Id, t.TicketCode, t.TechnicianId))
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.TicketId);
    }
}
