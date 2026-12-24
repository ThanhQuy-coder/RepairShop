using RepairShop.Application.Modules.Inventory.Commands;
using FluentValidation;

namespace RepairShop.Application.Modules.Inventory.Validators;

internal sealed class CreateInventoryTransactionCommandValidator : AbstractValidator<CreateInventoryTransactionCommand>
{
    public CreateInventoryTransactionCommandValidator()
    {
        RuleFor(x => x.PartId).NotEmpty();
        RuleFor(x => x.Type).NotEmpty().Must(t => t is "Import" or "IncreaseAdjustment" or "DownwardAdjustment")
            .WithMessage("Type phải là 'Import' hoặc 'IncreaseAdjustment' hoặc 'DownwardAdjustment'.");
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}