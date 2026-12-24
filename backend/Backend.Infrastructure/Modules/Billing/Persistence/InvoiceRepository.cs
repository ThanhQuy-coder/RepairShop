using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Billing.Persistence;
using RepairShop.Domain.Modules.Billing.Entities;

namespace RepairShop.Infrastructure.Modules.Billing.Persistence;

internal sealed class InvoiceRepository(IBillingDbContext context) : IInvoiceRepository
{
    public Task<Invoice?> GetByIdAsync(Guid id) =>
        context.Invoices.FirstOrDefaultAsync(i => i.Id == id);

    public Task<Invoice?> GetByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.RepairTicketId == ticketId, cancellationToken);

    public Task<bool> ExistsByTicketIdAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.Invoices.AnyAsync(i => i.RepairTicketId == ticketId, cancellationToken);

    public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default) =>
        await context.Invoices.AddAsync(invoice, cancellationToken);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
