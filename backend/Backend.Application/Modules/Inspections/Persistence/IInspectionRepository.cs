using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.Inspections.Entities;
using RepairShop.Domain.Modules.Inspections.Enums;

namespace RepairShop.Application.Modules.Inspections.Persistence;

internal interface IInspectionRepository
{
    Task<List<InspectionTemplate>> GetTemplatesAsync(DeviceType deviceType, InspectionType type);
    Task<InspectionResult?> GetResultAsync(Guid ticketId, InspectionType type);
    Task AddResultAsync(InspectionResult result);
    Task SaveChangesAsync();
}
