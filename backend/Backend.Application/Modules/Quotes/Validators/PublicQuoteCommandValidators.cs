using FluentValidation;
using RepairShop.Application.Modules.Quotes.Commands;

namespace RepairShop.Application.Modules.Quotes.Validators;

internal sealed class PublicApproveQuoteCommandValidator : AbstractValidator<PublicApproveQuoteCommand>
{
    public PublicApproveQuoteCommandValidator()
    {
        RuleFor(x => x.TicketCode)
            .NotEmpty()
            .Matches(@"^RT-\d{8}-\d{4,}$")
            .WithMessage("Mã phiếu không đúng định dạng.");

        RuleFor(x => x.QuoteId).NotEmpty();

        When(x => !string.IsNullOrWhiteSpace(x.Phone), () =>
        {
            RuleFor(x => x.Phone).MaximumLength(30);
        });
    }
}

internal sealed class PublicRejectQuoteCommandValidator : AbstractValidator<PublicRejectQuoteCommand>
{
    public PublicRejectQuoteCommandValidator()
    {
        RuleFor(x => x.TicketCode)
            .NotEmpty()
            .Matches(@"^RT-\d{8}-\d{4,}$")
            .WithMessage("Mã phiếu không đúng định dạng.");

        RuleFor(x => x.QuoteId).NotEmpty();

        When(x => !string.IsNullOrWhiteSpace(x.Phone), () =>
        {
            RuleFor(x => x.Phone).MaximumLength(30);
        });

        RuleFor(x => x.RejectReason)
            .NotEmpty()
            .WithMessage("Phải nêu lý do khi từ chối báo giá.")
            .MaximumLength(500);
    }
}
