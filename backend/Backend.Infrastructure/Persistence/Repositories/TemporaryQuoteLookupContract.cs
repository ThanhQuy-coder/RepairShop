using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Quotes.Contracts;
using RepairShop.Domain.Common.Enums;

namespace RepairShop.Infrastructure.Persistence.Repositories;

/// <summary>
/// Adapter tạm thời cung cấp IQuoteLookupContract cho Billing.
/// Sẽ được chuyển chính thức vào QuotesModule tại MIG-08.
/// </summary>
internal sealed class TemporaryQuoteLookupContract(AppDbContext context) : IQuoteLookupContract
{
    public Task<ApprovedQuoteSummaryDto?> GetApprovedByTicketIdAsync(
        Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Quotes
            .AsNoTracking()
            .Where(q => q.RepairTicketId == ticketId && q.Status == QuoteStatus.Approved)
            .Select(q => new ApprovedQuoteSummaryDto(q.Id, q.TotalAmount))
            .FirstOrDefaultAsync(cancellationToken);
}
