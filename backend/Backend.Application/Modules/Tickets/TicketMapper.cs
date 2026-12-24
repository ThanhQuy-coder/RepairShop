using RepairShop.Application.Modules.Customers.Contracts.DTOs;
using RepairShop.Application.Modules.Devices.Contracts.DTOs;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Domain.Modules.Tickets.Entities;

namespace RepairShop.Application.Modules.Tickets;

internal static class TicketMapper
{
    public static TicketResponse ToResponse(
        RepairTicket ticket,
        CustomerSummaryDto? customer = null,
        DeviceSummaryDto? device = null,
        IReadOnlyDictionary<Guid, PartSummaryDto>? partsById = null,
        TicketInvoiceDto? invoice = null,
        TicketReviewDto? review = null) => new(
        ticket.Id, ticket.TicketCode, ticket.CustomerId, ticket.DeviceId, ticket.Status.Code,
        ticket.IssueReported, ticket.Notes, ticket.ConditionNotes, ticket.RiskWarning, ticket.ReceivedAt,
        customer?.FullName,
        customer?.Phone,
        device?.DeviceType.ToString(),
        device?.Brand,
        device?.Model,
        device?.SerialNumber,
        ticket.DiagnosisResult,
        ticket.RootCause,
        ticket.RecommendedRepair,
        ticket.RequiredPartsNote,
        ticket.CompletionNotes,
        review is null
            ? null
            : new TicketReviewResponse(review.Id, review.Rating, review.Comment, review.CreatedAt),
        ticket.Images?.Select(i => new TicketImageResponse(
            i.Id, i.ImageUrl, i.ImageType.ToString(), i.UploadedAt)).ToList(),
        ticket.TicketParts?.Select(tp =>
        {
            var partName = partsById is not null && partsById.TryGetValue(tp.PartId, out var part)
                ? part.Name
                : tp.PartId.ToString();
            return new TicketPartResponse(tp.Id, partName, tp.Quantity, tp.UnitPriceAtUse, tp.Subtotal);
        }).ToList(),
        invoice is null
            ? null
            : new TicketInvoiceResponse(invoice.Id, invoice.TotalAmount,
                invoice.PaymentMethod, invoice.PaidAt, invoice.CreatedAt));
}
