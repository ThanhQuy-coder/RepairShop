using RepairShop.Application.Modules.AIAdvisory.Commands.GetAIAdvice;
using RepairShop.Application.Modules.AIAdvisory.Commands.GetConsultation;
using RepairShop.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace RepairShop.API.Controllers;

[ApiController]
[Route("api/ai")]
public class AIAdvisoryController : ControllerBase
{
    private readonly IMediator _mediator;
    public AIAdvisoryController(IMediator mediator) => _mediator = mediator;

    [HttpPost("advice")]
    [Authorize(Policy = AuthorizationPolicies.CustomerOrReceptionist)]
    public async Task<IActionResult> GetAdvice(GetAIAdviceCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpPost("consult")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicAiConsultPolicy")]
    public async Task<IActionResult> Consult(
        GetConsultationCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}
