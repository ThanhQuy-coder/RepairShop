using MediatR;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Modules.Devices.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Application.Modules.Tickets.DTOs;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Domain.Common;

namespace RepairShop.Application.Modules.Tickets.Queries;

internal sealed class TrackTicketByCodeQueryHandler(
    IRepairTicketRepository ticketRepository,
    IDeviceLookupContract deviceLookup,
    ITicketQuotesLookup quotesLookup)
    : IRequestHandler<TrackTicketByCodeQuery, PublicTicketTrackingResponse>
{
    private static readonly Dictionary<string, string> StatusLabels = new()
    {
        [RepairStatusCodes.CheckedIn] = "Đã tiếp nhận",
        [RepairStatusCodes.Assigned] = "Đã phân công kỹ thuật viên",
        [RepairStatusCodes.Diagnosing] = "Đang kiểm tra",
        [RepairStatusCodes.WaitingApproval] = "Chờ khách xác nhận báo giá",
        [RepairStatusCodes.OnHold] = "Tạm hoãn",
        [RepairStatusCodes.WaitingParts] = "Chờ linh kiện",
        [RepairStatusCodes.InRepair] = "Đang sửa chữa",
        [RepairStatusCodes.QaTesting] = "Đang kiểm thử",
        [RepairStatusCodes.ReadyForPickup] = "Sẵn sàng bàn giao",
        [RepairStatusCodes.Delivered] = "Đã bàn giao",
        [RepairStatusCodes.ClosedRejected] = "Đã đóng (từ chối báo giá)"
    };

    public async Task<PublicTicketTrackingResponse> Handle(
        TrackTicketByCodeQuery request, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByTicketCodeForTrackingAsync(request.TicketCode)
            ?? throw new NotFoundException("Phiếu sửa chữa", request.TicketCode);

        var device = await deviceLookup.GetByIdAsync(ticket.DeviceId, cancellationToken);
        var deviceLabel = device is null ? "Thiết bị" : $"{device.Brand} {device.Model}";

        var history = ticket.StatusHistories
            .OrderBy(h => h.ChangedAt)
            .Select(h => new PublicStatusHistoryItem(
                h.Status.Code,
                StatusLabels.GetValueOrDefault(h.Status.Code, h.Status.Name),
                h.ChangedAt))
            .ToList();

        var mappedQuote = await quotesLookup.GetLatestPublicQuoteByTicketIdAsync(ticket.Id, cancellationToken);

        return new PublicTicketTrackingResponse(
            ticket.TicketCode,
            deviceLabel,
            ticket.Status.Code,
            StatusLabels.GetValueOrDefault(ticket.Status.Code, ticket.Status.Name),
            history,
            null,
            mappedQuote);
    }
}
