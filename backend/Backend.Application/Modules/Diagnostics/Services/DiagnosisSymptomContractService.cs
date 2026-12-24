using RepairShop.Application.Modules.Diagnostics.Contracts;
using RepairShop.Application.Modules.Diagnostics.Contracts.DTOs;
using RepairShop.Application.Modules.Diagnostics.Persistence;

namespace RepairShop.Application.Modules.Diagnostics.Services;

internal sealed class DiagnosisSymptomContractService(IDiagnosisSymptomRepository repository) : IDiagnosisSymptomContract
{
    public async Task<IReadOnlyList<DiagnosisSymptomDto>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var items = await repository.GetByIdsAsync(ids);
        return items.Select(s => new DiagnosisSymptomDto(
            s.Id, s.Name, s.DeviceType.ToString(), s.IsActive, s.SortOrder)).ToList();
    }
}
