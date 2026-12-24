using RepairShop.Application.Modules.AIAdvisory.Commands.GetAIAdvice;
using RepairShop.Domain.Common.Enums;
using FluentValidation;

namespace RepairShop.Application.Modules.AIAdvisory.Validators;

internal sealed class GetAIAdviceCommandValidator : AbstractValidator<GetAIAdviceCommand>
{
    public GetAIAdviceCommandValidator()
    {
        RuleFor(x => x.DeviceType)
            .NotEmpty()
            .Must(t => Enum.TryParse<DeviceType>(t, ignoreCase: true, out _))
            .WithMessage($"DeviceType phải là một trong các giá trị: {string.Join(", ", Enum.GetNames<DeviceType>())}.");

        RuleFor(x => x.Brand).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Model).NotEmpty().MaximumLength(100);

        RuleFor(x => x.IssueDescription)
            .NotEmpty().WithMessage("Vui lòng mô tả tình trạng thiết bị.")
            .MaximumLength(500).WithMessage("Mô tả không vượt quá 500 ký tự."); // khớp giới hạn AI Contract Task 6.3
    }
}