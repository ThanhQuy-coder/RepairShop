namespace RepairShop.Application.Modules.Tickets.DTOs;

public record UsePartResponse(Guid TicketPartId, string PartName, int Quantity, decimal UnitPriceAtUse, decimal Subtotal);
