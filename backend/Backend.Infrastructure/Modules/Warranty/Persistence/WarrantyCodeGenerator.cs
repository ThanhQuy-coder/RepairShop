using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Warranty.Persistence;

namespace RepairShop.Infrastructure.Modules.Warranty.Persistence;

internal sealed class WarrantyCodeGenerator(IWarrantyDbContext context) : IWarrantyCodeGenerator
{
    private const int MaxRetry = 5;

    public async Task<string> GenerateUniqueCodeAsync()
    {
        for (var attempt = 0; attempt < MaxRetry; attempt++)
        {
            var code = $"WR-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            if (!await context.Warranties.AnyAsync(w => w.WarrantyCode == code))
                return code;
        }
        return $"WR-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
    }
}
