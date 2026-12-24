using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RepairShop.Application.Modules.Quotes.Commands;
using RepairShop.Application.Modules.Quotes.Queries;
using RepairShop.Shared.Authorization;

namespace RepairShop.API.Controllers;

[ApiController]
[Route("api/quotes")]
public class QuotesController(IMediator mediator) : ControllerBase
{
    public record CreateQuoteBody(string Description, List<QuoteItemInput> Items);

    [HttpPost("~/api/tickets/{id:guid}/quotes")]
    [Authorize(Policy = AuthorizationPolicies.ReceptionistOrAdmin)]
    public async Task<IActionResult> CreateQuote(Guid id, CreateQuoteBody body)
    {
        var result = await mediator.Send(new CreateQuoteCommand(id, body.Description, body.Items));
        return CreatedAtAction(nameof(GetTicketQuotes), new { id }, result);
    }

    [HttpGet("~/api/tickets/{id:guid}/quotes")]
    [Authorize]
    public async Task<IActionResult> GetTicketQuotes(Guid id)
    {
        var result = await mediator.Send(new GetTicketQuotesQuery(id));
        return Ok(result);
    }

    [HttpPatch("{id:guid}/approve")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Approve(Guid id)
    {
        var result = await mediator.Send(new ApproveQuoteCommand(id));
        return Ok(result);
    }

    public record RejectBody(string RejectReason);

    [HttpPatch("{id:guid}/reject")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Reject(Guid id, RejectBody body)
    {
        var result = await mediator.Send(new RejectQuoteCommand(id, body.RejectReason));
        return Ok(result);
    }

    public record PublicApproveQuoteBody(string? Phone);
    public record PublicRejectQuoteBody(string? Phone, string RejectReason);

    [HttpPatch("~/api/public/tickets/{ticketCode}/quotes/{quoteId:guid}/approve")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicTrackingPolicy")]
    public async Task<IActionResult> PublicApproveQuote(
        string ticketCode,
        Guid quoteId,
        [FromBody] PublicApproveQuoteBody? body,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new PublicApproveQuoteCommand(ticketCode, quoteId, body?.Phone),
            cancellationToken);
        return Ok(result);
    }

    [HttpPatch("~/api/public/tickets/{ticketCode}/quotes/{quoteId:guid}/reject")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicTrackingPolicy")]
    public async Task<IActionResult> PublicRejectQuote(
        string ticketCode,
        Guid quoteId,
        [FromBody] PublicRejectQuoteBody body,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new PublicRejectQuoteCommand(ticketCode, quoteId, body.Phone, body.RejectReason),
            cancellationToken);
        return Ok(result);
    }
}
