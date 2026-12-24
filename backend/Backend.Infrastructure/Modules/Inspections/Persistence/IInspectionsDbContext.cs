using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Inspections.Entities;

namespace RepairShop.Infrastructure.Modules.Inspections.Persistence;

internal interface IInspectionsDbContext
{
    DbSet<InspectionResult> InspectionResults { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
