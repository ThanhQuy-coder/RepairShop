using RepairShop.Domain.Modules.Billing;

namespace RepairShop.Application.Common.Interfaces;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id);
    Task SaveChangesAsync();
}
