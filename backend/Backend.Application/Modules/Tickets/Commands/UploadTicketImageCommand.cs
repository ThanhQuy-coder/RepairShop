using MediatR;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Domain.Modules.Tickets.Enums;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record UploadTicketImageCommand(
    Guid TicketId,
    Stream FileStream,
    string FileName,
    ImageType ImageType,
    string? Caption) : IRequest<TicketImageResponse>;
