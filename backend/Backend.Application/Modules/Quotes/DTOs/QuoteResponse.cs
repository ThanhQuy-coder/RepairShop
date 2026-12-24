namespace RepairShop.Application.Modules.Quotes.DTOs;

public record QuoteResponse(Guid Id, Guid TicketId, string Description, decimal TotalAmount,
    string Status, List<QuoteItemResponse> Items, DateTime CreatedAt, int Version = 1, Guid? PreviousQuoteId = null);
