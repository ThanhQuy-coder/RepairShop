using Microsoft.EntityFrameworkCore;
using RepairShop.Application.Modules.Content.Persistence;
using RepairShop.Domain.Modules.Content.Entities;

namespace RepairShop.Infrastructure.Modules.Content.Persistence;

internal sealed class ArticleRepository(IContentDbContext context) : IArticleRepository
{
    public Task<Article?> GetByIdAsync(Guid id) =>
        context.Articles.FirstOrDefaultAsync(a => a.Id == id);

    public async Task<(List<Article> Items, int Total)> SearchAsync(bool? published, int page, int pageSize)
    {
        var query = context.Articles.AsQueryable();
        if (published is not null) query = query.Where(a => a.IsPublished == published);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(a => a.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task AddAsync(Article article) => await context.Articles.AddAsync(article);
    public void Update(Article article) => context.Articles.Update(article);
    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
