using RepairShop.Application.Common.Validation;

namespace RepairShop.Application.Modules.Catalog.Validators;

public static class ImageFileValidator
{
    public const long MaxFileSizeBytes = ImageFileSecurityValidator.MaxFileSizeBytes;

    public static string ValidateAndBuildSafeFileName(
        Stream? stream,
        string? clientFileName,
        string? contentType = null,
        long? declaredLength = null) =>
        ImageFileSecurityValidator.ValidateAndBuildSafeFileName(
            stream,
            clientFileName,
            contentType,
            declaredLength,
            prefix: "service");
}
