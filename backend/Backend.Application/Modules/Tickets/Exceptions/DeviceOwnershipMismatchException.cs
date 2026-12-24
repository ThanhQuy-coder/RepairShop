namespace RepairShop.Application.Modules.Tickets.Exceptions;

public class DeviceOwnershipMismatchException : Exception
{
    public DeviceOwnershipMismatchException(Guid deviceId, Guid customerId)
        : base($"Thiết bị '{deviceId}' không thuộc về khách hàng '{customerId}'.") { }
}
