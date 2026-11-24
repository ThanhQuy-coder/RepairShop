using MediatR;
using RepairShop.Application.Modules.Quotes.DTOs;

namespace RepairShop.Application.Modules.Quotes.Commands;

public record RespondQuoteCommand(Guid QuoteId, string Decision, string? RejectReason) : IRequest<QuoteResponse>;
