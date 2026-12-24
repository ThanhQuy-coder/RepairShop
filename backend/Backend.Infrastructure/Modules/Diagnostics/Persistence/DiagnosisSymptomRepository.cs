using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Diagnostics.Persistence;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.Diagnostics.Entities;

namespace RepairShop.Infrastructure.Modules.Diagnostics.Persistence;

internal sealed class DiagnosisSymptomRepository(IDiagnosticsDbContext context) : IDiagnosisSymptomRepository
{
    public Task<List<DiagnosisSymptom>> ListAsync(DeviceType? deviceType, bool? isActive)
    {
        var query = context.DiagnosisSymptoms.AsQueryable();
        if (deviceType is not null) query = query.Where(s => s.DeviceType == deviceType);
        if (isActive is not null) query = query.Where(s => s.IsActive == isActive);
        return query.OrderBy(s => s.DeviceType).ThenBy(s => s.SortOrder).ThenBy(s => s.Name).ToListAsync();
    }

    public Task<DiagnosisSymptom?> GetByIdAsync(Guid id) =>
        context.DiagnosisSymptoms.FirstOrDefaultAsync(s => s.Id == id);

    public Task<List<DiagnosisSymptom>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.Distinct().ToList();
        return context.DiagnosisSymptoms.Where(s => idList.Contains(s.Id)).ToListAsync();
    }

    public Task AddAsync(DiagnosisSymptom symptom) => context.DiagnosisSymptoms.AddAsync(symptom).AsTask();

    public void Update(DiagnosisSymptom symptom) => context.DiagnosisSymptoms.Update(symptom);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
