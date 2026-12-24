using RepairShop.Application.Modules.Inventory.Commands;
using RepairShop.Domain.Common.Enums;
using FluentValidation;

namespace RepairShop.Application.Modules.Inventory.Validators;

internal sealed class CreatePartCommandValidator : AbstractValidator<CreatePartCommand>
{
    public CreatePartCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CostPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinStockThreshold).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.CompatibleDeviceType)
            .Must(t => t == null || Enum.TryParse<DeviceType>(t, ignoreCase: true, out _))
            .WithMessage($"CompatibleDeviceType phải là một trong các giá trị: {string.Join(", ", Enum.GetNames<DeviceType>())} hoặc để trống (dùng chung).");
    }
}

internal sealed class UpdatePartCommandValidator : AbstractValidator<UpdatePartCommand>
{
    public UpdatePartCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CostPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinStockThreshold).GreaterThanOrEqualTo(0);
    }
}