using RepairShop.Application.Modules.AIAdvisory.DTOs;

namespace RepairShop.Application.Modules.AIAdvisory.Services;

internal interface IAIConsultationService
{
    Task<ConsultationResponse> GetConsultationAsync(
        ConsultationRequest request,
        CancellationToken cancellationToken = default);
}
