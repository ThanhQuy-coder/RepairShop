using FluentValidation;
using RepairShop.Application.Modules.Quotes.Commands;

namespace RepairShop.Application.Modules.Quotes.Validators;

internal sealed class RejectQuoteCommandValidator : AbstractValidator<RejectQuoteCommand>
{
    public RejectQuoteCommandValidator()
    {
        RuleFor(x => x.QuoteId).NotEmpty();
        RuleFor(x => x.RejectReason).NotEmpty().WithMessage("Phải nêu lý do khi từ chối báo giá.").MaximumLength(500);
    }
}
