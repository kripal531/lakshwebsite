using System.Linq.Expressions;
using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Application.Interfaces;
using Laksh.Domain.Common;
using Laksh.Domain.Entities;
using Laksh.Domain.Enums;
using Laksh.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Laksh.Infrastructure.Repositories;

public class Repository<T>(LakshDbContext db) : IRepository<T> where T : BaseEntity
{
    protected readonly LakshDbContext Db = db;
    protected DbSet<T> Set => Db.Set<T>();

    public virtual Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) =>
        (predicate is null ? Set : Set.Where(predicate)).ToListAsync(ct);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
        Set.AnyAsync(predicate, ct);

    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) =>
        predicate is null ? Set.CountAsync(ct) : Set.CountAsync(predicate, ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) => await Set.AddAsync(entity, ct);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);

    protected static async Task<PagedResult<TE>> PageAsync<TE>(IQueryable<TE> q, PagedQuery p, CancellationToken ct)
    {
        var total = await q.CountAsync(ct);
        var items = await q.Skip((p.Page - 1) * p.PageSize).Take(p.PageSize).ToListAsync(ct);
        return new PagedResult<TE> { Items = items, Page = p.Page, PageSize = p.PageSize, TotalCount = total };
    }
}

public class ServiceRepository(LakshDbContext db) : Repository<Service>(db), IServiceRepository
{
    public Task<List<Service>> GetOrderedAsync(bool publishedOnly, CancellationToken ct = default) =>
        Set.AsNoTracking().Include(s => s.Faqs)
            .Where(s => !publishedOnly || s.IsPublished)
            .OrderBy(s => s.DisplayOrder).ThenBy(s => s.Title).ToListAsync(ct);

    public Task<Service?> GetBySlugAsync(string slug, bool publishedOnly, CancellationToken ct = default) =>
        Set.AsNoTracking().Include(s => s.Faqs)
            .FirstOrDefaultAsync(s => s.Slug == slug && (!publishedOnly || s.IsPublished), ct);
}

public class ProjectRepository(LakshDbContext db) : Repository<Project>(db), IProjectRepository
{
    public Task<PagedResult<Project>> SearchAsync(ProjectQuery query, bool publicOnly, CancellationToken ct = default)
    {
        IQueryable<Project> q = Set.AsNoTracking().Include(p => p.Category).Include(p => p.Images).AsSplitQuery();
        if (publicOnly) q = q.Where(p => p.IsPublished && p.Category!.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Category)) q = q.Where(p => p.Category!.Slug == query.Category);
        if (query.Status.HasValue) q = q.Where(p => p.Status == query.Status);
        if (query.Featured.HasValue) q = q.Where(p => p.IsFeatured == query.Featured);
        if (!publicOnly && query.Published.HasValue) q = q.Where(p => p.IsPublished == query.Published);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = $"%{query.Search.Trim()}%";
            q = q.Where(p => EF.Functions.ILike(p.Title, s) || EF.Functions.ILike(p.Location ?? "", s));
        }
        q = query.Sort switch
        {
            "updated" => q.OrderByDescending(p => p.UpdatedAt),
            "title" => q.OrderBy(p => p.Title),
            _ => q.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CompletionDate ?? p.StartDate).ThenByDescending(p => p.CreatedAt)
        };
        return PageAsync(q, query, ct);
    }

    public Task<Project?> GetBySlugAsync(string slug, bool publicOnly, CancellationToken ct = default) =>
        Set.AsNoTracking().Include(p => p.Category).Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Slug == slug && (!publicOnly || p.IsPublished), ct);

    public Task<Project?> GetWithDetailsAsync(int id, CancellationToken ct = default) =>
        Set.Include(p => p.Category).Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<List<Project>> GetPublishedForSitemapAsync(CancellationToken ct = default) =>
        Set.AsNoTracking().Where(p => p.IsPublished).OrderBy(p => p.Id).ToListAsync(ct);
}

public class GalleryRepository(LakshDbContext db) : Repository<GalleryImage>(db), IGalleryRepository
{
    public Task<List<GalleryImage>> GetImagesAsync(string? categorySlug, bool publishedOnly, CancellationToken ct = default)
    {
        IQueryable<GalleryImage> q = Set.AsNoTracking().Include(i => i.Category);
        if (publishedOnly) q = q.Where(i => i.IsPublished && (i.Category == null || i.Category.IsActive));
        if (!string.IsNullOrWhiteSpace(categorySlug)) q = q.Where(i => i.Category!.Slug == categorySlug);
        return q.OrderBy(i => i.DisplayOrder).ThenByDescending(i => i.CreatedAt).ToListAsync(ct);
    }
}

public class EnquiryRepository(LakshDbContext db) : Repository<Enquiry>(db), IEnquiryRepository
{
    private IQueryable<Enquiry> Filter(EnquiryQuery query)
    {
        IQueryable<Enquiry> q = Set.AsNoTracking();
        if (query.Status.HasValue) q = q.Where(e => e.Status == query.Status);
        if (!string.IsNullOrWhiteSpace(query.ProjectType)) q = q.Where(e => e.ProjectType == query.ProjectType);
        if (query.From.HasValue) q = q.Where(e => e.CreatedAt >= DateTime.SpecifyKind(query.From.Value, DateTimeKind.Utc));
        if (query.To.HasValue) q = q.Where(e => e.CreatedAt < DateTime.SpecifyKind(query.To.Value.Date.AddDays(1), DateTimeKind.Utc));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = $"%{query.Search.Trim()}%";
            q = q.Where(e => EF.Functions.ILike(e.Name, s) || EF.Functions.ILike(e.Phone, s) ||
                             EF.Functions.ILike(e.Email ?? "", s) || EF.Functions.ILike(e.ProjectLocation, s));
        }
        return query.Sort switch
        {
            "oldest" => q.OrderBy(e => e.CreatedAt),
            "name" => q.OrderBy(e => e.Name),
            _ => q.OrderByDescending(e => e.CreatedAt)
        };
    }

    public Task<PagedResult<Enquiry>> SearchAsync(EnquiryQuery query, CancellationToken ct = default) =>
        PageAsync(Filter(query), query, ct);

    public Task<List<Enquiry>> ExportAsync(EnquiryQuery query, CancellationToken ct = default) =>
        Filter(query).Take(10000).ToListAsync(ct);

    public Task<Enquiry?> GetWithNotesAsync(int id, CancellationToken ct = default) =>
        Set.Include(e => e.Notes).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<Dictionary<EnquiryStatus, int>> CountByStatusAsync(CancellationToken ct = default) =>
        await Set.GroupBy(e => e.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
}
