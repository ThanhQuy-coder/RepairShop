using MediatR;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Catalog.Validators;

namespace RepairShop.Application.Modules.Catalog.Commands;

public record UploadServiceImageCommand(
    Stream FileStream,
    string FileName,
    string? ContentType = null,
    long? FileLength = null) : IRequest<UploadedFileResult>;

internal sealed class UploadServiceImageCommandHandler : IRequestHandler<UploadServiceImageCommand, UploadedFileResult>
{
    private readonly IFileStorageService? _fileStorageService;

    public UploadServiceImageCommandHandler(IFileStorageService? fileStorageService = null) =>
        _fileStorageService = fileStorageService;

    public async Task<UploadedFileResult> Handle(UploadServiceImageCommand request, CancellationToken cancellationToken)
    {
        var safeFileName = ImageFileValidator.ValidateAndBuildSafeFileName(
            request.FileStream,
            request.FileName,
            request.ContentType,
            request.FileLength);

        if (_fileStorageService is null)
            throw new InvalidOperationException("Dịch vụ lưu trữ file chưa được cấu hình.");

        return await _fileStorageService.UploadImageAsync(
            request.FileStream,
            safeFileName,
            "fixora/services");
    }
}
