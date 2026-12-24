using RepairShop.Domain.Modules.Content.Entities;

namespace RepairShop.Application.Modules.Content.Persistence;

internal interface IArticleRepository
{
    Task<Article?> GetByIdAsync(Guid id);
    Task<(List<Article> Items, int Total)> SearchAsync(bool? published, int page, int pageSize);
    Task AddAsync(Article article);
    void Update(Article article);
    Task SaveChangesAsync();
}
