using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RepairShop.Application.Modules.Inspections;
using RepairShop.Domain.Modules.Inspections.Enums;
using RepairShop.Shared.Authorization;

namespace RepairShop.API.Controllers;

[ApiController]
[Route("api/tickets")]
public class TicketInspectionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TicketInspectionsController(IMediator mediator) => _mediator = mediator;

    [HttpGet("{id:guid}/inspections/{type}")]
    [Authorize]
    public async Task<IActionResult> GetInspection(Guid id, InspectionType type) =>
        Ok(await _mediator.Send(new GetInspectionQuery(id, type)));

    [HttpGet("{id:guid}/inspection-templates/{type}")]
    [Authorize]
    public async Task<IActionResult> GetInspectionTemplates(Guid id, InspectionType type) =>
        Ok(await _mediator.Send(new GetInspectionTemplatesQuery(id, type)));

    [HttpPut("{id:guid}/inspections/{type}")]
    [Authorize(Roles = Roles.Technician)]
    public async Task<IActionResult> SaveInspection(Guid id, InspectionType type, SaveInspectionBody body) =>
        Ok(await _mediator.Send(new SaveInspectionCommand(id, type, body.Items)));

    public record SaveInspectionBody(List<InspectionItemInput> Items);
}
