using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Application.Modules.Tickets.Persistence;

internal interface IRepairStatusRepository
{
    Task<RepairStatus> GetByCodeAsync(string code);
}
