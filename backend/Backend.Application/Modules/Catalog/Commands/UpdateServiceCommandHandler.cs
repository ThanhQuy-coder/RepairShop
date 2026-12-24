using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Catalog.Contracts.Ports;
using RepairShop.Application.Modules.Catalog.DTOs;
using RepairShop.Application.Modules.Catalog.Persistence;
using RepairShop.Application.Modules.Catalog.Validators;

namespace RepairShop.Application.Modules.Catalog.Commands;

internal sealed class UpdateServiceCommandHandler : IRequestHandler<UpdateServiceCommand, ServiceResponse>
{
    private readonly IServiceRepository _serviceRepository;
    private readonly IServiceRatingLookup _ratingLookup;
    private readonly IFileStorageService? _fileStorageService;

    public UpdateServiceCommandHandler(
        IServiceRepository serviceRepository,
        IServiceRatingLookup ratingLookup,
        IFileStorageService? fileStorageService = null)
    {
        _serviceRepository = serviceRepository;
        _ratingLookup = ratingLookup;
        _fileStorageService = fileStorageService;
    }

    public async Task<ServiceResponse> Handle(UpdateServiceCommand request, CancellationToken cancellationToken)
    {
        var service = await _serviceRepository.GetByIdAsync(request.Id)
            ?? throw new NotFoundException("Dịch vụ", request.Id);

        var oldImageUrl = service.ImageUrl;
        var finalImageUrl = service.ImageUrl;

        if (request.ImageStream is not null)
        {
            var safeFileName = ImageFileValidator.ValidateAndBuildSafeFileName(
                request.ImageStream,
                request.ImageFileName,
                request.ImageContentType,
                request.ImageLength);

            if (_fileStorageService is null)
                throw new InvalidOperationException("Dịch vụ lưu trữ file chưa được cấu hình.");

            var uploaded = await _fileStorageService.UploadImageAsync(
                request.ImageStream,
                safeFileName,
                "fixora/services");

            finalImageUrl = uploaded.Url;

            if (!string.IsNullOrWhiteSpace(oldImageUrl) &&
                !string.Equals(oldImageUrl, finalImageUrl, StringComparison.OrdinalIgnoreCase))
            {
                await _fileStorageService.DeleteImageAsync(oldImageUrl);
            }
        }
        else if (request.RemoveImage)
        {
            finalImageUrl = null;
            if (!string.IsNullOrWhiteSpace(oldImageUrl) && _fileStorageService is not null)
            {
                await _fileStorageService.DeleteImageAsync(oldImageUrl);
            }
        }
        else if (request.ImageUrl is not null)
        {
            finalImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
            if (!string.IsNullOrWhiteSpace(oldImageUrl) &&
                !string.Equals(oldImageUrl, finalImageUrl, StringComparison.OrdinalIgnoreCase) &&
                _fileStorageService is not null)
            {
                await _fileStorageService.DeleteImageAsync(oldImageUrl);
            }
        }

        service.UpdateInfo(request.Name, request.Description, request.BasePrice, request.DeviceType, finalImageUrl);
        _serviceRepository.Update(service);
        await _serviceRepository.SaveChangesAsync();

        var ratingStats = await _ratingLookup.GetServiceRatingStatsAsync([service.Id], cancellationToken);
        var (avgRating, reviewCount) = ratingStats.GetValueOrDefault(service.Id, (0.0, 0));

        return new ServiceResponse(
            service.Id,
            service.Name,
            service.Description,
            service.BasePrice,
            service.DeviceType,
            service.IsActive,
            service.ImageUrl,
            avgRating,
            reviewCount);
    }
}
