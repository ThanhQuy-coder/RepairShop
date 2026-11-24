namespace RepairShop.Application.Modules.Inventory.DTOs;

public record UsePartResponse(Guid TicketPartId, string PartName, int Quantity, decimal UnitPriceAtUse, decimal Subtotal);
