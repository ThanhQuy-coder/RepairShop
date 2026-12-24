using RepairShop.Application.Modules.Notifications.Contracts;
using MediatR;
using RepairShop.Application.Common.Authorization;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Diagnostics.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Tickets;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Exceptions;

using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.Commands;

public record SubmitDiagnosisCommand(
    Guid TicketId,
    string? DiagnosisResult,
    string? RootCause,
    string? RecommendedRepair,
    string? RequiredPartsNote,
    string? TechnicalNote,
    IReadOnlyList<Guid>? DiagnosisSymptomIds = null,
    string? DiagnosisResultOther = null,
    IReadOnlyList<Guid>? RequiredPartIds = null,
    IReadOnlyList<Guid>? RecommendedServiceIds = null) : IRequest<TicketResponse>;

public class SubmitDiagnosisCommandHandler : IRequestHandler<SubmitDiagnosisCommand, TicketResponse>
{
    private readonly IRepairTicketRepository _ticketRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IRepairStatusRepository _statusRepository;
    private readonly IDiagnosisSymptomContract _symptomContract;
    private readonly IInventoryReadContract _inventoryRead;
    private readonly IServiceCatalogContract _serviceCatalog;
    private readonly INotificationService _notificationService;

    public SubmitDiagnosisCommandHandler(
        IRepairTicketRepository ticketRepository,
        ICurrentUserService currentUser,
        IRepairStatusRepository statusRepository,
        IDiagnosisSymptomContract symptomContract,
        IInventoryReadContract inventoryRead,
        IServiceCatalogContract serviceCatalog,
        INotificationService notificationService)
    {
        _ticketRepository = ticketRepository;
        _currentUser = currentUser;
        _statusRepository = statusRepository;
        _symptomContract = symptomContract;
        _inventoryRead = inventoryRead;
        _serviceCatalog = serviceCatalog;
        _notificationService = notificationService;
    }

    public async Task<TicketResponse> Handle(SubmitDiagnosisCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        TicketAccessGuard.EnsureCanAccess(ticket, _currentUser);

        if (ticket.Status.Code == RepairStatusCodes.Assigned)
        {
            var diagnosingStatus = await _statusRepository.GetByCodeAsync(RepairStatusCodes.Diagnosing);
            ticket.StartDiagnosis(diagnosingStatus, _currentUser.UserId!.Value);
            _ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last());
        }

        var diagnosisResult = await BuildDiagnosisResultAsync(request, ticket.Device.DeviceType, cancellationToken);
        var requiredPartsNote = await BuildRequiredPartsNoteAsync(request.RequiredPartIds, cancellationToken);
        var recommendedRepair = await BuildRecommendedRepairAsync(request.RecommendedServiceIds, cancellationToken);

        // Không đổi trạng thái — chỉ ghi dữ liệu, nên KHÔNG tạo StatusHistory, không cần TrackNewX
        ticket.SubmitDiagnosis(diagnosisResult, request.RootCause,
            recommendedRepair, requiredPartsNote);

        if (!string.IsNullOrWhiteSpace(request.TechnicalNote))
            ticket.AddNote(request.TechnicalNote);

        await _ticketRepository.SaveChangesAsync();

        await _notificationService.CreateAsync(
            ticket.ReceptionistId,
            NotificationTypes.DiagnosisCompleted,
            "Kỹ thuật viên đã hoàn tất chẩn đoán",
            $"Phiếu {ticket.TicketCode} đã có kết quả chẩn đoán, vui lòng kiểm tra và lập báo giá.",
            "Ticket",
            ticket.Id);

        return TicketMapper.ToResponse(ticket);
    }

    private async Task<string> BuildDiagnosisResultAsync(
        SubmitDiagnosisCommand request, RepairShop.Domain.Common.Enums.DeviceType deviceType, CancellationToken cancellationToken)
    {
        var ids = request.DiagnosisSymptomIds ?? [];
        var symptoms = await _symptomContract.GetByIdsAsync(ids, cancellationToken);
        if (symptoms.Count != ids.Distinct().Count() ||
            symptoms.Any(s => !s.IsActive || !string.Equals(s.DeviceType, deviceType.ToString(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException("Danh sách triệu chứng chẩn đoán không hợp lệ.");

        var values = symptoms.OrderBy(s => s.SortOrder).Select(s => s.Name).ToList();
        if (!string.IsNullOrWhiteSpace(request.DiagnosisResultOther))
            values.Add($"Khác: {request.DiagnosisResultOther.Trim()}");
        if (values.Count == 0 && !string.IsNullOrWhiteSpace(request.DiagnosisResult))
            values.Add(request.DiagnosisResult.Trim());
        if (values.Count == 0)
            throw new DomainException("Vui lòng chọn ít nhất một triệu chứng hoặc nhập nội dung khác.");
        return string.Join("; ", values);
    }

    private async Task<string?> BuildRequiredPartsNoteAsync(
        IReadOnlyList<Guid>? ids, CancellationToken cancellationToken)
    {
        if (ids is null || ids.Count == 0) return null;
        var partsById = await _inventoryRead.GetPartsByIdsAsync(ids, cancellationToken);
        var parts = partsById.Values.ToList();
        if (parts.Count != ids.Distinct().Count() || parts.Any(p => !p.IsActive))
            throw new DomainException("Danh sách linh kiện không hợp lệ.");

        var quantities = await _inventoryRead.GetStockQuantitiesByPartIdsAsync(
            parts.Select(p => p.Id), cancellationToken);

        foreach (var part in parts)
        {
            if (!quantities.TryGetValue(part.Id, out var qty) || qty <= 0)
                throw new DomainException($"Linh kiện '{part.Name}' hiện không còn tồn kho.");
        }

        return string.Join("; ", parts.OrderBy(p => p.Name).Select(p => $"{p.Name} ({p.Sku})"));
    }

    private async Task<string?> BuildRecommendedRepairAsync(IReadOnlyList<Guid>? ids, CancellationToken cancellationToken)
    {
        if (ids is null || ids.Count == 0) return null;
        var services = await _serviceCatalog.GetByIdsAsync(ids, cancellationToken);
        if (services.Count != ids.Distinct().Count() || services.Values.Any(s => !s.IsActive))
            throw new DomainException("Danh sách dịch vụ sửa chữa không hợp lệ.");
        return string.Join("; ", services.Values.OrderBy(s => s.Name).Select(s => s.Name));
    }
}
