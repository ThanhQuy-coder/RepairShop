using RepairShop.Shared.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RepairShop.Application.Modules.Billing.Commands;

namespace RepairShop.API.Controllers;

[ApiController]
[Route("api/invoices")]
public class InvoicesController : ControllerBase
{
    private readonly IMediator _mediator;
    public InvoicesController(IMediator mediator) => _mediator = mediator;

    public record PayBody(DateTime? PaidAt);

    [HttpPatch("{id:guid}/pay")]
    [Authorize(Policy = AuthorizationPolicies.ReceptionistOrAdmin)]
    public async Task<IActionResult> Pay(Guid id, PayBody body)
    {
        var result = await _mediator.Send(new MarkInvoicePaidCommand(id, body.PaidAt));
        return Ok(result);
    }

    public record CreateInvoiceBody(string PaymentMethod);

    [HttpPost("~/api/tickets/{id:guid}/invoice")]
    [Authorize(Policy = AuthorizationPolicies.ReceptionistOrAdmin)]
    public async Task<IActionResult> CreateInvoice(Guid id, CreateInvoiceBody body)
    {
        var result = await _mediator.Send(new CreateInvoiceCommand(id, body.PaymentMethod));
        return Ok(result);
    }
}
