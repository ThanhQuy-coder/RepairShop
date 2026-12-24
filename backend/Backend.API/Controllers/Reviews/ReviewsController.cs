using RepairShop.Shared.Authorization;
using RepairShop.Application.Modules.Reviews.Commands;
using RepairShop.Application.Modules.Reviews.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RepairShop.API.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ReviewsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [AllowAnonymous] // Public chỉ thấy visible=true
    public async Task<IActionResult> GetPublicReviews([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetReviewsQuery(true, page, pageSize));
        return Ok(result);
    }

    [HttpGet("by-service/{serviceId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReviewsByService(
        Guid serviceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _mediator.Send(new GetServiceReviewsQuery(serviceId, page, pageSize));
        return Ok(result);
    }

    [HttpGet("~/api/services/{id:guid}/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetServiceReviews(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _mediator.Send(new GetServiceReviewsQuery(id, page, pageSize));
        return Ok(result);
    }

    [HttpGet("admin")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> GetAllReviews([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetReviewsQuery(null, page, pageSize));
        return Ok(result);
    }

    public record ToggleVisibilityBody(bool IsVisible);

    [HttpPatch("{id:guid}/visibility")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> ToggleVisibility(Guid id, ToggleVisibilityBody body)
    {
        await _mediator.Send(new ToggleReviewVisibilityCommand(id, body.IsVisible));
        return NoContent();
    }

    public record CreateReviewBody(int Rating, string? Comment);

    [HttpPost("~/api/tickets/{id:guid}/review")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> CreateReview(Guid id, CreateReviewBody body)
    {
        var result = await _mediator.Send(new CreateReviewCommand(id, body.Rating, body.Comment));
        return CreatedAtAction("GetById", "Tickets", new { id }, result);
    }
}
