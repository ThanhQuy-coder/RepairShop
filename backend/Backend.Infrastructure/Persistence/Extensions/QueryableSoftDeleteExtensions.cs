using RepairShop.Domain.Common;

namespace RepairShop.Infrastructure.Persistence.Extensions;

public static class QueryableSoftDeleteExtensions
{
    public static IQueryable<T> WhereNotDeleted<T>(this IQueryable<T> query)
        where T : BaseEntity =>
        query.Where(entity => entity.DeletedAt == null);
}
