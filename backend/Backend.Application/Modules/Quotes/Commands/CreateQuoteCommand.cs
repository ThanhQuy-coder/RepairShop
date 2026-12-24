using MediatR;
using RepairShop.Application.Modules.Quotes.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

public record QuoteItemInput(string ItemType, int Quantity, Guid? PartId, Guid? ServiceId);

public record CreateQuoteCommand(Guid TicketId, string Description, List<QuoteItemInput> Items)
    : IRequest<QuoteResponse>;
