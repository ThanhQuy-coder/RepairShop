using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Inspections.Persistence;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Domain.Modules.Inspections.Entities;
using RepairShop.Domain.Modules.Inspections.Enums;
using RepairShop.Shared.Authorization;

namespace RepairShop.Application.Modules.Inspections;

internal static class InspectionMapper
{
    public static InspectionResponse ToResponse(
        Guid ticketId, InspectionType type, IEnumerable<InspectionItemResult> items) =>
        new(ticketId, type.ToString(), items.Select(x =>
            new InspectionItemResponse(x.Id, x.TemplateId, x.ItemNameSnapshot, x.Status, x.Note)).ToList());
}

internal static class InspectionAccessHelper
{
    public static void EnsureStaffCanAccess(TicketAccessSummaryDto ticket, ICurrentUserService currentUser)
    {
        if (currentUser.Role == Roles.Technician && ticket.TechnicianId != currentUser.UserId)
            throw new ForbiddenException("Bạn chỉ được thao tác trên phiếu sửa chữa đã được phân công cho mình.");

        if (currentUser.Role == Roles.Customer)
            throw new ForbiddenException("Khách hàng không có quyền thao tác nghiệp vụ trên phiếu sửa chữa.");
    }

    public static void EnsureCustomerOwns(TicketAccessSummaryDto ticket, ICurrentUserService currentUser)
    {
        if (ticket.CustomerUserId is null || ticket.CustomerUserId != currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền truy cập phiếu sửa chữa này.");
    }
}

internal sealed class GetInspectionQueryHandler(
    ITicketLookupContract ticketLookup,
    IInspectionRepository inspections,
    ICurrentUserService currentUser)
    : IRequestHandler<GetInspectionQuery, InspectionResponse>
{
    public async Task<InspectionResponse> Handle(
        GetInspectionQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketLookup.GetAccessSummaryAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        if (currentUser.Role == Roles.Customer)
            InspectionAccessHelper.EnsureCustomerOwns(ticket, currentUser);
        else
            InspectionAccessHelper.EnsureStaffCanAccess(ticket, currentUser);

        var result = await inspections.GetResultAsync(request.TicketId, request.InspectionType);
        return InspectionMapper.ToResponse(request.TicketId, request.InspectionType, result?.Items ?? []);
    }
}

internal sealed class GetInspectionTemplatesQueryHandler(
    ITicketLookupContract ticketLookup,
    IInspectionRepository inspections,
    ICurrentUserService currentUser)
    : IRequestHandler<GetInspectionTemplatesQuery, List<InspectionTemplateResponse>>
{
    public async Task<List<InspectionTemplateResponse>> Handle(
        GetInspectionTemplatesQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketLookup.GetAccessSummaryAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        InspectionAccessHelper.EnsureStaffCanAccess(ticket, currentUser);

        var templates = await inspections.GetTemplatesAsync(ticket.DeviceType, request.InspectionType);
        return templates.Select(x => new InspectionTemplateResponse(
            x.Id, x.Name, x.DeviceType?.ToString(), x.InspectionType.ToString(), x.SortOrder)).ToList();
    }
}

internal sealed class SaveInspectionCommandHandler(
    ITicketLookupContract ticketLookup,
    IInspectionRepository inspections,
    ICurrentUserService currentUser)
    : IRequestHandler<SaveInspectionCommand, InspectionResponse>
{
    public async Task<InspectionResponse> Handle(
        SaveInspectionCommand request, CancellationToken cancellationToken)
    {
        var ticket = await ticketLookup.GetAccessSummaryAsync(request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketId);

        InspectionAccessHelper.EnsureStaffCanAccess(ticket, currentUser);

        var templates = request.InspectionType == InspectionType.RepairVerification
            ? []
            : await inspections.GetTemplatesAsync(ticket.DeviceType, request.InspectionType);
        var templateMap = templates.ToDictionary(x => x.Id);
        ValidateItems(request, templateMap);

        var result = await inspections.GetResultAsync(request.TicketId, request.InspectionType);
        if (result is null)
        {
            result = new InspectionResult(request.TicketId, request.InspectionType, currentUser.UserId!.Value);
            await inspections.AddResultAsync(result);
        }

        var items = request.Items.Select(item =>
        {
            var name = request.InspectionType == InspectionType.RepairVerification
                ? item.ItemName
                : templateMap[item.TemplateId!.Value].Name;
            return new InspectionItemResult(result.Id, item.TemplateId, name, item.Status, item.Note);
        });
        result.ReplaceItems(items);
        await inspections.SaveChangesAsync();
        return InspectionMapper.ToResponse(request.TicketId, request.InspectionType, result.Items);
    }

    private static void ValidateItems(
        SaveInspectionCommand request,
        IReadOnlyDictionary<Guid, InspectionTemplate> templates)
    {
        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.Status))
                throw new ValidationException([new FluentValidation.Results.ValidationFailure("Items", "Trạng thái kiểm tra không được để trống.")]);

            var needsNote = request.InspectionType switch
            {
                InspectionType.Functional => item.Status is "Fail" or "NotTested",
                InspectionType.Appearance => item.Status is "Damaged" or "Unknown",
                InspectionType.RepairVerification => item.Status is "PartiallyFixed" or "NotFixed" or "UnableToVerify",
                _ => false
            };
            if (needsNote && string.IsNullOrWhiteSpace(item.Note))
                throw new ValidationException([new FluentValidation.Results.ValidationFailure("Items", $"Mục '{item.ItemName}' cần ghi chú.")]);

            if (request.InspectionType != InspectionType.RepairVerification &&
                (item.TemplateId is null || !templates.ContainsKey(item.TemplateId.Value)))
                throw new ValidationException([new FluentValidation.Results.ValidationFailure("Items", "Tiêu chí checklist không hợp lệ.")]);
        }
    }
}
