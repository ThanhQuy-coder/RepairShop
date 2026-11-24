using RepairShop.Application.Common.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace RepairShop.Application.Modules.Tickets.Commands;

public class UploadTicketImageCommandHandler : IRequestHandler<UploadTicketImageCommand, TicketImageResponse>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<UploadTicketImageCommandHandler> _logger;

    public UploadTicketImageCommandHandler(
        IRepairTicketRepository ticketRepository,
        IFileStorageService fileStorageService,
        ICurrentUserService currentUser,
        ILogger<UploadTicketImageCommandHandler> logger)
    {
        _ticketRepository = ticketRepository;
        _fileStorageService = fileStorageService;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<TicketImageResponse> Handle(UploadTicketImageCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, _currentUser);

        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("Không xác định được người upload từ token.");

        // Kiểm tra rule trước khi upload để không tạo ảnh mồ côi trên Cloudinary.
        ticket.EnsureCanAddImage(request.ImageType);

        // Các ràng buộc nghiệp vụ đã được kiểm tra trước khi upload để tránh tạo ảnh mồ côi.
        var uploadResult = await _fileStorageService.UploadImageAsync(
            request.FileStream, request.FileName, folder: $"repair_shop/tickets/{ticket.TicketCode}");

        // Domain tự enforce: đúng loại ảnh + đúng trạng thái mới cho thêm (Task 4.5)
        ticket.AddImage(uploadResult.Url, request.ImageType, userId, request.Caption);

        var newImage = ticket.Images.Last();
        _ticketRepository.TrackNewImage(newImage);

        await _ticketRepository.SaveChangesAsync();

        _logger.LogInformation("Upload ảnh {ImageType} cho ticket {TicketCode}", request.ImageType, ticket.TicketCode);

        var image = ticket.Images.Last();
        return new TicketImageResponse(image.Id, image.ImageUrl, image.ImageType.ToString(), image.UploadedAt);
    }
}