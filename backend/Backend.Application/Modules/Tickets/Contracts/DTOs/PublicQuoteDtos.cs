namespace RepairShop.Application.Modules.Tickets.Contracts.DTOs;

public record PublicQuoteDto(
    Guid Id,
    string Description,
    decimal TotalAmount,
    string Status,
    int Version,
    DateTime CreatedAt,
    string? RejectReason,
    List<PublicQuoteItemDto> Items);

public record PublicQuoteItemDto(
    Guid Id,
    string ItemType,
    string Description,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);
