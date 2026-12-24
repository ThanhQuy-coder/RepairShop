using RepairShop.Application.Modules.Diagnostics.Contracts.DTOs;

namespace RepairShop.Application.Modules.Diagnostics.Contracts;

public interface IDiagnosisSymptomContract
{
    Task<IReadOnlyList<DiagnosisSymptomDto>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
}
