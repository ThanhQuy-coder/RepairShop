using RepairShop.Application.Modules.Tickets.Contracts.DTOs;

namespace RepairShop.Application.Modules.Tickets.DTOs;

public record PublicTicketTrackingResponse(
    string TicketCode,
    string DeviceLabel,
    string Status,
    string StatusLabel,
    List<PublicStatusHistoryItem> StatusHistory,
    DateTime? EstimatedCompletion,
    PublicQuoteDto? LatestQuote = null);

public record PublicStatusHistoryItem(string Status, string StatusLabel, DateTime ChangedAt);