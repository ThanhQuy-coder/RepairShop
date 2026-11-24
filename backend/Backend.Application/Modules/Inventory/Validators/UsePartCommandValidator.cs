using FluentValidation;
using RepairShop.Application.Modules.Inventory.Commands;

namespace RepairShop.Application.Modules.Inventory.Validators;

public class UsePartCommandValidator : AbstractValidator<UsePartCommand>
{
    public UsePartCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.PartId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
