using MediatR;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Reviews.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Reviews.Entities;

namespace RepairShop.Application.Modules.Reviews.Commands;

internal sealed class CreateReviewCommandHandler(
    ITicketLookupContract ticketLookup,
    IReviewRepository reviewRepository,
    ICurrentUserService currentUser,
    ILogger<CreateReviewCommandHandler> logger)
    : IRequestHandler<CreateReviewCommand, ReviewResponse>
{
    public async Task<ReviewResponse> Handle(
        CreateReviewCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketLookup.GetAccessSummaryAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (ticket.CustomerUserId is null || ticket.CustomerUserId != currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền truy cập phiếu sửa chữa này.");

        if (ticket.StatusCode != RepairStatusCodes.Delivered)
            throw new DomainException("Chỉ đánh giá được sau khi thiết bị đã được bàn giao.");

        if (await reviewRepository.ExistsByTicketIdAsync(ticket.TicketId, cancellationToken))
            throw new DomainException("Ticket này đã được đánh giá trước đó.");

        var review = new Review(ticket.TicketId, ticket.CustomerId, request.Rating, request.Comment);
        await reviewRepository.AddAsync(review, cancellationToken);
        await reviewRepository.SaveChangesAsync();

        logger.LogInformation("Ticket {TicketCode} nhận Review {Rating} sao", ticket.TicketCode, request.Rating);

        return new ReviewResponse(review.Id, review.Rating, review.Comment, review.CreatedAt);
    }
}
