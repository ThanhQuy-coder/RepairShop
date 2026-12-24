namespace RepairShop.Infrastructure.Persistence;

/// <summary>
/// Cổng truy vấn CHỈ ĐỌC (AsNoTracking, 0 phương thức ghi) dành riêng cho whitelist 3 bộ
/// truy vấn tổng hợp/lọc đa bảng nặng: ReportsQueryService, SlaQueryService, ReviewQueryService (DEC-13).
/// </summary>
internal interface IReadOnlyDbContext
{
    IQueryable<TEntity> Set<TEntity>() where TEntity : class;
}
