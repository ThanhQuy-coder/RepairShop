using FluentValidation;
using RepairShop.Application.Modules.Tickets.Commands;

namespace RepairShop.Application.Modules.Tickets.Validators;

internal sealed class UsePartCommandValidator : AbstractValidator<UsePartCommand>
{
    public UsePartCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.PartId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
