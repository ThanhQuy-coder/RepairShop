using RepairShop.Application.Modules.Tickets.Contracts.DTOs;
using RepairShop.Application.Modules.Tickets.Contracts.Ports;
using RepairShop.Domain.Modules.Tickets;

namespace RepairShop.Application.Modules.Tickets;

internal static class TicketMapper
{
    public static TicketResponse ToResponse(
        RepairTicket ticket,
        TicketInvoiceDto? invoice = null,
        TicketReviewDto? review = null) => new(
        ticket.Id, ticket.TicketCode, ticket.CustomerId, ticket.DeviceId, ticket.Status.Code,
        ticket.IssueReported, ticket.Notes, ticket.ConditionNotes, ticket.RiskWarning, ticket.ReceivedAt,
        ticket.Customer?.FullName,
        ticket.Customer?.Phone,
        ticket.Device?.DeviceType.ToString(),
        ticket.Device?.Brand,
        ticket.Device?.Model,
        ticket.Device?.SerialNumber,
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
        ticket.TicketParts?.Select(tp => new TicketPartResponse(
            tp.Id, tp.Part?.Name ?? tp.PartId.ToString(), tp.Quantity,
            tp.UnitPriceAtUse, tp.Subtotal)).ToList(),
        invoice is null
            ? null
            : new TicketInvoiceResponse(invoice.Id, invoice.TotalAmount,
                invoice.PaymentMethod, invoice.PaidAt, invoice.CreatedAt));
}
