namespace RepairShop.Application.Modules.Tickets.Persistence;

internal interface ITicketCodeGenerator
{
    Task<string> GenerateUniqueCodeAsync();
}
