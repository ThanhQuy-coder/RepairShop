using FluentValidation;
using RepairShop.Application.Modules.Warranty.Commands;

namespace RepairShop.Application.Modules.Warranty.Validators;

internal sealed class CreateWarrantyCommandValidator : AbstractValidator<CreateWarrantyCommand>
{
    public CreateWarrantyCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.WarrantyPackageId).NotEmpty();
    }
}
