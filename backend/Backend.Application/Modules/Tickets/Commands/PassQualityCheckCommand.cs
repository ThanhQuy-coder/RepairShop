using MediatR;
using RepairShop.Application.Modules.Tickets.DTOs;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record PassQualityCheckCommand(
    Guid TicketId,
    string FunctionalCheckNotes,       // Chức năng thiết bị
    string CosmeticCheckNotes,         // Tình trạng ngoại hình
    string OriginalIssueResolvedNotes  // Các lỗi ban đầu đã khắc phục hay chưa
) : IRequest<TicketResponse>;
