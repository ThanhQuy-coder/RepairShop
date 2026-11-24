namespace RepairShop.Application.Common.Interfaces;

public interface IWarrantyCodeGenerator
{
    Task<string> GenerateUniqueCodeAsync();
}
