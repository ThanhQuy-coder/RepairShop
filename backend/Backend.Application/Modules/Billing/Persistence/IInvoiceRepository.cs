using RepairShop.Domain.Modules.Billing.Entities;

namespace RepairShop.Application.Modules.Billing.Persistence;

internal interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id);
    Task<Invoice?> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default);
    Task SaveChangesAsync();
}
