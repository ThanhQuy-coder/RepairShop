using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RepairShop.Application.Modules.Warranty.Commands;
using RepairShop.Application.Modules.Warranty.Queries;
using RepairShop.Shared.Authorization;

namespace RepairShop.API.Controllers;

[ApiController]
[Route("api/warranty")]
public class WarrantyController : ControllerBase
{
    private readonly IMediator _mediator;
    public WarrantyController(IMediator mediator) => _mediator = mediator;

    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyWarranties()
    {
        var result = await _mediator.Send(new GetMyWarrantiesQuery());
        return Ok(result);
    }

    [HttpGet("staff/search")]
    [Authorize(Policy = AuthorizationPolicies.ReceptionistOrAdmin)]
    public async Task<IActionResult> SearchForStaff(
        [FromQuery] string? phone, [FromQuery] string? warrantyCode, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new SearchWarrantyForStaffQuery(phone, warrantyCode), cancellationToken));

    public record CreateWarrantyBody(Guid WarrantyPackageId);

    [HttpPost("~/api/tickets/{id:guid}/warranty")]
    [Authorize(Policy = AuthorizationPolicies.ReceptionistOrAdmin)]
    public async Task<IActionResult> CreateWarranty(Guid id, CreateWarrantyBody body)
    {
        var result = await _mediator.Send(new CreateWarrantyCommand(id, body.WarrantyPackageId));
        return Ok(result);
    }

    [HttpGet("~/api/tickets/{id:guid}/warranty")]
    [Authorize]
    public async Task<IActionResult> GetWarranty(Guid id)
    {
        var result = await _mediator.Send(new GetWarrantyByTicketQuery(id));
        return Ok(result);
    }

    public record WarrantyClaimBody(string IssueReported, DateOnly AppointmentDate, Guid TimeSlotId);

    [HttpPost("~/api/tickets/{id:guid}/warranty-claim")]
    [Authorize(Roles = "Customer,Receptionist,Admin")]
    public async Task<IActionResult> CreateWarrantyClaim(Guid id, WarrantyClaimBody body)
    {
        var result = await _mediator.Send(new CreateWarrantyClaimCommand(
            id, body.IssueReported, body.AppointmentDate, body.TimeSlotId));
        return CreatedAtAction("GetById", "Tickets", new { id = result.Id }, result);
    }

    [HttpGet("~/api/public/warranties/{warrantyCode}/tracking")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicTrackingPolicy")]
    public async Task<IActionResult> TrackWarranty(string warrantyCode, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new TrackWarrantyByCodeQuery(warrantyCode), cancellationToken);
        return Ok(result);
    }
}