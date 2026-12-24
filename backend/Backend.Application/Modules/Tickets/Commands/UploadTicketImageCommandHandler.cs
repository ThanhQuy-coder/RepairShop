using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Tickets.Authorization;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;

namespace RepairShop.Application.Modules.Tickets.Commands;

internal sealed class UploadTicketImageCommandHandler(
    IRepairTicketRepository ticketRepository,
    IFileStorageService fileStorageService,
    ICurrentUserService currentUser,
    ILogger<UploadTicketImageCommandHandler> logger)
    : IRequestHandler<UploadTicketImageCommand, TicketImageResponse>
{
    public async Task<TicketImageResponse> Handle(UploadTicketImageCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, currentUser);

        var userId = currentUser.UserId
            ?? throw new UnauthorizedAccessException("Không xác định được người upload từ token.");

        ticket.EnsureCanAddImage(request.ImageType);

        var uploadResult = await fileStorageService.UploadImageAsync(
            request.FileStream, request.FileName, folder: $"repair_shop/tickets/{ticket.TicketCode}");

        ticket.AddImage(uploadResult.Url, request.ImageType, userId, request.Caption);

        var newImage = ticket.Images.Last();
        ticketRepository.TrackNewImage(newImage);

        await ticketRepository.SaveChangesAsync();

        logger.LogInformation("Upload ảnh {ImageType} cho ticket {TicketCode}", request.ImageType, ticket.TicketCode);

        var image = ticket.Images.Last();
        return new TicketImageResponse(image.Id, image.ImageUrl, image.ImageType.ToString(), image.UploadedAt);
    }
}
