namespace RepairShop.Application.Modules.Warranty.Persistence;

internal interface IWarrantyCodeGenerator
{
    Task<string> GenerateUniqueCodeAsync();
}
