using RepairShop.Domain.Modules.Inventory.Exceptions;
using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Domain.Modules.Inventory.Exceptions;

public class InsufficientStockException : DomainException
{
    public InsufficientStockException(string partName, int requested, int available)
        : base($"Không đủ tồn kho linh kiện '{partName}'. Yêu cầu {requested}, hiện còn {available}.") { }
}
