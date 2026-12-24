using MediatR;
using RepairShop.Application.Modules.Quotes.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

public record RejectQuoteCommand(Guid QuoteId, string RejectReason) : IRequest<QuoteResponse>;
