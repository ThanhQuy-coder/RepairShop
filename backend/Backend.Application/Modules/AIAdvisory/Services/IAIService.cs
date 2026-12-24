using RepairShop.Application.Modules.AIAdvisory.DTOs;

namespace RepairShop.Application.Modules.AIAdvisory.Services;

internal interface IAIService
{
    Task<AIAdviceResult> GetAdviceAsync(AIAdviceRequest request, CancellationToken cancellationToken = default);
}
