using Microsoft.EntityFrameworkCore;
using RepairShop.Domain.Modules.Diagnostics.Entities;

namespace RepairShop.Infrastructure.Modules.Diagnostics.Persistence;

internal interface IDiagnosticsDbContext
{
    DbSet<DiagnosisSymptom> DiagnosisSymptoms { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
