using FluentValidation;
using RepairShop.Application.Modules.Tickets.Commands;

namespace RepairShop.Application.Modules.Tickets.Validators;

public class FailQualityCheckCommandValidator : AbstractValidator<FailQualityCheckCommand>
{
    public FailQualityCheckCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.FailureReason).NotEmpty().WithMessage("Phải ghi lý do QA không đạt.").MaximumLength(500);
    }
}
