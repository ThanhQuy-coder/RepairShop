using FluentValidation;
using RepairShop.Application.Modules.Billing.Commands;
using RepairShop.Domain.Modules.Billing.Enums;

namespace RepairShop.Application.Modules.Billing.Validators;

internal sealed class CreateInvoiceCommandValidator : AbstractValidator<CreateInvoiceCommand>
{
    public CreateInvoiceCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.PaymentMethod)
            .NotEmpty()
            .Must(m => Enum.TryParse<PaymentMethod>(m, ignoreCase: true, out _))
            .WithMessage($"PaymentMethod phải là một trong các giá trị: {string.Join(", ", Enum.GetNames<PaymentMethod>())}.");
    }
}
