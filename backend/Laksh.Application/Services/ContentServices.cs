using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Application.Interfaces;
using Laksh.Application.Mapping;
using Laksh.Domain.Entities;
using Laksh.Domain.Enums;

namespace Laksh.Application.Services;

internal static class SlugUtil
{
    public static async Task<string> UniqueAsync(string? requested, string fallbackSource,
        Func<string, Task<bool>> exists)
    {
        var baseSlug = SlugHelper.Generate(string.IsNullOrWhiteSpace(requested) ? fallbackSource : requested);
        if (string.IsNullOrEmpty(baseSlug)) baseSlug = "item";
        var slug = baseSlug;
        var i = 2;
        while (await exists(slug)) slug = $"{baseSlug}-{i++}";
        return slug;
    }

    public static void ApplyOrder<T>(IEnumerable<T> items, IReadOnlyList<int> orderedIds, Action<T, int> set, Func<T, int> id)
    {
        var map = items.ToDictionary(id);
        for (var i = 0; i < orderedIds.Count; i++)
            if (map.TryGetValue(orderedIds[i], out var item)) set(item, i + 1);
    }
}

// ================= Services (offerings) =================
public class ServiceCatalogService(IServiceRepository repo, IUnitOfWork uow, IFileStorageService files)
{
    public async Task<List<ServiceDto>> ListAsync(bool publishedOnly, CancellationToken ct) =>
        (await repo.GetOrderedAsync(publishedOnly, ct)).Select(s => s.ToDto(publishedOnly)).ToList();

    public async Task<ServiceDto> GetBySlugAsync(string slug, CancellationToken ct) =>
        (await repo.GetBySlugAsync(slug, true, ct) ?? throw new NotFoundException("Service not found.")).ToDto();

    public async Task<ServiceDto> GetAsync(int id, CancellationToken ct) =>
        (await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Service not found.")).ToDto(false);

    public async Task<ServiceDto> CreateAsync(UpsertServiceRequest r, CancellationToken ct)
    {
        var slug = await SlugUtil.UniqueAsync(r.Slug, r.Title, s => repo.AnyAsync(x => x.Slug == s, ct));
        var entity = new Service();
        entity.Apply(r, slug);
        if (entity.DisplayOrder == 0) entity.DisplayOrder = await repo.CountAsync(null, ct) + 1;
        await repo.AddAsync(entity, ct);
        await uow.SaveChangesAsync(ct);
        return entity.ToDto(false);
    }

    public async Task<ServiceDto> UpdateAsync(int id, UpsertServiceRequest r, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Service not found.");
        var slug = await SlugUtil.UniqueAsync(r.Slug, r.Title, s => repo.AnyAsync(x => x.Slug == s && x.Id != id, ct));
        var oldImage = entity.ImageUrl;
        entity.Apply(r, slug);
        await uow.SaveChangesAsync(ct);
        if (oldImage != entity.ImageUrl) await files.DeleteAsync(oldImage, ct);
        return entity.ToDto(false);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Service not found.");
        repo.Remove(entity);
        await uow.SaveChangesAsync(ct);
        await files.DeleteAsync(entity.ImageUrl, ct);
    }

    public async Task ReorderAsync(ReorderRequest r, CancellationToken ct)
    {
        var all = await repo.ListAsync(null, ct);
        SlugUtil.ApplyOrder(all, r.OrderedIds, (s, o) => s.DisplayOrder = o, s => s.Id);
        await uow.SaveChangesAsync(ct);
    }
}

// ================= Project categories =================
public class ProjectCategoryService(IRepository<ProjectCategory> repo, IRepository<Project> projects, IUnitOfWork uow)
{
    public async Task<List<CategoryDto>> ListAsync(bool activeOnly, CancellationToken ct)
    {
        var cats = await repo.ListAsync(activeOnly ? c => c.IsActive : null, ct);
        var result = new List<CategoryDto>();
        foreach (var c in cats.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name))
        {
            var count = await projects.CountAsync(p => p.CategoryId == c.Id && (!activeOnly || p.IsPublished), ct);
            result.Add(new CategoryDto(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive, count));
        }
        return result;
    }

    public async Task<CategoryDto> CreateAsync(UpsertCategoryRequest r, CancellationToken ct)
    {
        var slug = await SlugUtil.UniqueAsync(r.Slug, r.Name, s => repo.AnyAsync(x => x.Slug == s, ct));
        var c = new ProjectCategory { Name = r.Name.Trim(), Slug = slug, DisplayOrder = r.DisplayOrder, IsActive = r.IsActive };
        await repo.AddAsync(c, ct);
        await uow.SaveChangesAsync(ct);
        return new CategoryDto(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive, 0);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpsertCategoryRequest r, CancellationToken ct)
    {
        var c = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Category not found.");
        c.Slug = await SlugUtil.UniqueAsync(r.Slug, r.Name, s => repo.AnyAsync(x => x.Slug == s && x.Id != id, ct));
        c.Name = r.Name.Trim();
        c.DisplayOrder = r.DisplayOrder;
        c.IsActive = r.IsActive;
        await uow.SaveChangesAsync(ct);
        return new CategoryDto(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive, await projects.CountAsync(p => p.CategoryId == id, ct));
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var c = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Category not found.");
        if (await projects.AnyAsync(p => p.CategoryId == id, ct))
            throw new BusinessRuleException("This category still has projects. Move or delete them first, or mark the category inactive.");
        repo.Remove(c);
        await uow.SaveChangesAsync(ct);
    }
}

// ================= Projects =================
public class ProjectService(
    IProjectRepository repo, IRepository<ProjectCategory> categories, IRepository<ProjectImage> images,
    IUnitOfWork uow, IFileStorageService files)
{
    public async Task<PagedResult<ProjectSummaryDto>> SearchAsync(ProjectQuery q, bool publicOnly, CancellationToken ct) =>
        (await repo.SearchAsync(q, publicOnly, ct)).Map(p => p.ToSummaryDto());

    public async Task<ProjectDetailDto> GetBySlugAsync(string slug, CancellationToken ct) =>
        (await repo.GetBySlugAsync(slug, true, ct) ?? throw new NotFoundException("Project not found.")).ToDetailDto();

    public async Task<ProjectDetailDto> GetAsync(int id, CancellationToken ct) =>
        (await repo.GetWithDetailsAsync(id, ct) ?? throw new NotFoundException("Project not found.")).ToDetailDto();

    public async Task<ProjectDetailDto> CreateAsync(UpsertProjectRequest r, CancellationToken ct)
    {
        await EnsureCategory(r.CategoryId, ct);
        var slug = await SlugUtil.UniqueAsync(r.Slug, r.Title, s => repo.AnyAsync(x => x.Slug == s, ct));
        var p = new Project();
        p.Apply(r, slug);
        await repo.AddAsync(p, ct);
        await uow.SaveChangesAsync(ct);
        return await GetAsync(p.Id, ct);
    }

    public async Task<ProjectDetailDto> UpdateAsync(int id, UpsertProjectRequest r, CancellationToken ct)
    {
        var p = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project not found.");
        await EnsureCategory(r.CategoryId, ct);
        var slug = await SlugUtil.UniqueAsync(r.Slug, r.Title, s => repo.AnyAsync(x => x.Slug == s && x.Id != id, ct));
        p.Apply(r, slug);
        await uow.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task SetPublishedAsync(int id, bool value, CancellationToken ct)
    {
        var p = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project not found.");
        if (value && p.Status is ProjectStatus.Draft or ProjectStatus.Archived)
            throw new BusinessRuleException("Set the status to Ongoing or Completed before publishing.");
        p.IsPublished = value;
        await uow.SaveChangesAsync(ct);
    }

    public async Task SetFeaturedAsync(int id, bool value, CancellationToken ct)
    {
        var p = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project not found.");
        p.IsFeatured = value;
        await uow.SaveChangesAsync(ct);
    }

    public async Task SetStatusAsync(int id, ProjectStatus status, CancellationToken ct)
    {
        var p = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project not found.");
        p.Status = status;
        if (status is ProjectStatus.Draft or ProjectStatus.Archived) p.IsPublished = false;
        await uow.SaveChangesAsync(ct);
    }

    /// <summary>Soft delete keeps project history in the database.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var p = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project not found.");
        p.IsDeleted = true;
        p.DeletedAt = DateTime.UtcNow;
        p.IsPublished = false;
        p.Slug = $"{p.Slug}-deleted-{p.Id}";
        await uow.SaveChangesAsync(ct);
    }

    public async Task<List<ProjectImageDto>> AddImagesAsync(int projectId, IEnumerable<(Stream Stream, string FileName, long Length)> uploads, CancellationToken ct)
    {
        var p = await repo.GetWithDetailsAsync(projectId, ct) ?? throw new NotFoundException("Project not found.");
        var order = p.Images.Count == 0 ? 0 : p.Images.Max(i => i.DisplayOrder);
        var added = new List<ProjectImage>();
        foreach (var (stream, name, length) in uploads)
        {
            var stored = await files.SaveImageAsync(stream, name, length, $"projects/{projectId}", ct);
            var img = new ProjectImage
            {
                ProjectId = projectId, ImageUrl = stored.Url, ThumbnailUrl = stored.ThumbnailUrl,
                AltText = $"{p.Title} – photo {order + 1}", DisplayOrder = ++order
            };
            await images.AddAsync(img, ct);
            added.Add(img);
        }
        await uow.SaveChangesAsync(ct);
        return added.Select(i => i.ToDto()).ToList();
    }

    public async Task<ProjectImageDto> UpdateImageAsync(int projectId, int imageId, UpdateImageMetaRequest r, CancellationToken ct)
    {
        var img = await GetImage(projectId, imageId, ct);
        img.AltText = r.AltText.Trim();
        img.Caption = Mappings.Clean(r.Caption);
        await uow.SaveChangesAsync(ct);
        return img.ToDto();
    }

    public async Task DeleteImageAsync(int projectId, int imageId, CancellationToken ct)
    {
        var img = await GetImage(projectId, imageId, ct);
        var p = await repo.GetByIdAsync(projectId, ct);
        if (p is not null && p.CoverImageUrl == img.ImageUrl) p.CoverImageUrl = null;
        images.Remove(img);
        await uow.SaveChangesAsync(ct);
        await files.DeleteAsync(img.ImageUrl, ct);
        await files.DeleteAsync(img.ThumbnailUrl, ct);
    }

    public async Task ReorderImagesAsync(int projectId, ReorderRequest r, CancellationToken ct)
    {
        var list = await images.ListAsync(i => i.ProjectId == projectId, ct);
        SlugUtil.ApplyOrder(list, r.OrderedIds, (i, o) => i.DisplayOrder = o, i => i.Id);
        await uow.SaveChangesAsync(ct);
    }

    public async Task SetCoverAsync(int projectId, int imageId, CancellationToken ct)
    {
        var img = await GetImage(projectId, imageId, ct);
        var p = await repo.GetByIdAsync(projectId, ct) ?? throw new NotFoundException("Project not found.");
        p.CoverImageUrl = img.ImageUrl;
        await uow.SaveChangesAsync(ct);
    }

    private async Task<ProjectImage> GetImage(int projectId, int imageId, CancellationToken ct)
    {
        var img = await images.GetByIdAsync(imageId, ct);
        if (img is null || img.ProjectId != projectId) throw new NotFoundException("Image not found.");
        return img;
    }

    private async Task EnsureCategory(int id, CancellationToken ct)
    {
        if (!await categories.AnyAsync(c => c.Id == id, ct))
            throw new BusinessRuleException("Selected category does not exist.");
    }
}

// ================= Gallery =================
public class GalleryService(IGalleryRepository repo, IRepository<GalleryCategory> categories, IUnitOfWork uow, IFileStorageService files)
{
    public async Task<List<GalleryImageDto>> ListAsync(string? category, bool publishedOnly, CancellationToken ct) =>
        (await repo.GetImagesAsync(category, publishedOnly, ct)).Select(i => i.ToDto()).ToList();

    public async Task<List<CategoryDto>> ListCategoriesAsync(bool activeOnly, CancellationToken ct)
    {
        var cats = await categories.ListAsync(activeOnly ? c => c.IsActive : null, ct);
        var result = new List<CategoryDto>();
        foreach (var c in cats.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name))
            result.Add(new CategoryDto(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive,
                await repo.CountAsync(i => i.CategoryId == c.Id && (!activeOnly || i.IsPublished), ct)));
        return result;
    }

    public async Task<CategoryDto> CreateCategoryAsync(UpsertCategoryRequest r, CancellationToken ct)
    {
        var slug = await SlugUtil.UniqueAsync(r.Slug, r.Name, s => categories.AnyAsync(x => x.Slug == s, ct));
        var c = new GalleryCategory { Name = r.Name.Trim(), Slug = slug, DisplayOrder = r.DisplayOrder, IsActive = r.IsActive };
        await categories.AddAsync(c, ct);
        await uow.SaveChangesAsync(ct);
        return new CategoryDto(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive, 0);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(int id, UpsertCategoryRequest r, CancellationToken ct)
    {
        var c = await categories.GetByIdAsync(id, ct) ?? throw new NotFoundException("Category not found.");
        c.Slug = await SlugUtil.UniqueAsync(r.Slug, r.Name, s => categories.AnyAsync(x => x.Slug == s && x.Id != id, ct));
        c.Name = r.Name.Trim();
        c.DisplayOrder = r.DisplayOrder;
        c.IsActive = r.IsActive;
        await uow.SaveChangesAsync(ct);
        return new CategoryDto(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive, await repo.CountAsync(i => i.CategoryId == id, ct));
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken ct)
    {
        var c = await categories.GetByIdAsync(id, ct) ?? throw new NotFoundException("Category not found.");
        foreach (var img in await repo.ListAsync(i => i.CategoryId == id, ct)) img.CategoryId = null;
        categories.Remove(c);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<List<GalleryImageDto>> UploadAsync(int? categoryId, IEnumerable<(Stream Stream, string FileName, long Length)> uploads, CancellationToken ct)
    {
        if (categoryId.HasValue && !await categories.AnyAsync(c => c.Id == categoryId, ct))
            throw new BusinessRuleException("Selected category does not exist.");
        var all = await repo.ListAsync(null, ct);
        var order = all.Count == 0 ? 0 : all.Max(i => i.DisplayOrder);
        var added = new List<GalleryImage>();
        foreach (var (stream, name, length) in uploads)
        {
            var stored = await files.SaveImageAsync(stream, name, length, "gallery", ct);
            var img = new GalleryImage
            {
                CategoryId = categoryId, ImageUrl = stored.Url, ThumbnailUrl = stored.ThumbnailUrl,
                AltText = Path.GetFileNameWithoutExtension(name).Replace('-', ' ').Replace('_', ' '),
                DisplayOrder = ++order, IsPublished = true
            };
            await repo.AddAsync(img, ct);
            added.Add(img);
        }
        await uow.SaveChangesAsync(ct);
        return added.Select(i => i.ToDto()).ToList();
    }

    public async Task<GalleryImageDto> UpdateAsync(int id, UpdateGalleryImageRequest r, CancellationToken ct)
    {
        var img = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Image not found.");
        if (r.CategoryId.HasValue && !await categories.AnyAsync(c => c.Id == r.CategoryId, ct))
            throw new BusinessRuleException("Selected category does not exist.");
        img.CategoryId = r.CategoryId;
        img.AltText = r.AltText.Trim();
        img.Caption = Mappings.Clean(r.Caption);
        img.IsPublished = r.IsPublished;
        await uow.SaveChangesAsync(ct);
        return (await repo.GetImagesAsync(null, false, ct)).First(i => i.Id == id).ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var img = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Image not found.");
        repo.Remove(img);
        await uow.SaveChangesAsync(ct);
        await files.DeleteAsync(img.ImageUrl, ct);
        await files.DeleteAsync(img.ThumbnailUrl, ct);
    }

    public async Task ReorderAsync(ReorderRequest r, CancellationToken ct)
    {
        var all = await repo.ListAsync(null, ct);
        SlugUtil.ApplyOrder(all, r.OrderedIds, (i, o) => i.DisplayOrder = o, i => i.Id);
        await uow.SaveChangesAsync(ct);
    }
}

// ================= FAQs =================
public class FaqService(IRepository<Faq> repo, IRepository<Service> services, IUnitOfWork uow)
{
    public async Task<List<FaqDto>> ListAsync(bool publishedOnly, CancellationToken ct) =>
        (await repo.ListAsync(publishedOnly ? f => f.IsPublished : null, ct))
            .OrderBy(f => f.Category).ThenBy(f => f.DisplayOrder).Select(f => f.ToDto()).ToList();

    public async Task<FaqDto> CreateAsync(UpsertFaqRequest r, CancellationToken ct)
    {
        await EnsureService(r.ServiceId, ct);
        var f = new Faq();
        Apply(f, r);
        await repo.AddAsync(f, ct);
        await uow.SaveChangesAsync(ct);
        return f.ToDto();
    }

    public async Task<FaqDto> UpdateAsync(int id, UpsertFaqRequest r, CancellationToken ct)
    {
        var f = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("FAQ not found.");
        await EnsureService(r.ServiceId, ct);
        Apply(f, r);
        await uow.SaveChangesAsync(ct);
        return f.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var f = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("FAQ not found.");
        repo.Remove(f);
        await uow.SaveChangesAsync(ct);
    }

    private static void Apply(Faq f, UpsertFaqRequest r)
    {
        f.Question = r.Question.Trim();
        f.Answer = r.Answer.Trim();
        f.Category = Mappings.Clean(r.Category);
        f.ServiceId = r.ServiceId;
        f.DisplayOrder = r.DisplayOrder;
        f.IsPublished = r.IsPublished;
    }

    private async Task EnsureService(int? id, CancellationToken ct)
    {
        if (id.HasValue && !await services.AnyAsync(s => s.Id == id, ct))
            throw new BusinessRuleException("Linked service does not exist.");
    }
}

// ================= Testimonials =================
public class TestimonialService(IRepository<Testimonial> repo, IUnitOfWork uow)
{
    public async Task<List<TestimonialDto>> ListAsync(bool publishedOnly, CancellationToken ct) =>
        (await repo.ListAsync(publishedOnly ? t => t.IsPublished && t.ConsentConfirmed : null, ct))
            .OrderBy(t => t.DisplayOrder).ThenByDescending(t => t.CreatedAt).Select(t => t.ToDto()).ToList();

    public async Task<TestimonialDto> CreateAsync(UpsertTestimonialRequest r, CancellationToken ct)
    {
        var t = new Testimonial();
        Apply(t, r);
        await repo.AddAsync(t, ct);
        await uow.SaveChangesAsync(ct);
        return t.ToDto();
    }

    public async Task<TestimonialDto> UpdateAsync(int id, UpsertTestimonialRequest r, CancellationToken ct)
    {
        var t = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Testimonial not found.");
        Apply(t, r);
        await uow.SaveChangesAsync(ct);
        return t.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var t = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Testimonial not found.");
        repo.Remove(t);
        await uow.SaveChangesAsync(ct);
    }

    private static void Apply(Testimonial t, UpsertTestimonialRequest r)
    {
        t.CustomerName = r.CustomerName.Trim();
        t.Quote = r.Quote.Trim();
        t.Designation = Mappings.Clean(r.Designation);
        t.ProjectReference = Mappings.Clean(r.ProjectReference);
        t.Rating = r.Rating;
        t.ConsentConfirmed = r.ConsentConfirmed;
        t.IsPublished = r.IsPublished && r.ConsentConfirmed;
        t.DisplayOrder = r.DisplayOrder;
    }
}

// ================= Site settings =================
public class SiteSettingsService(IRepository<SiteSetting> repo, IUnitOfWork uow)
{
    private async Task<SiteSetting> GetOrCreateAsync(CancellationToken ct)
    {
        var s = (await repo.ListAsync(null, ct)).OrderBy(x => x.Id).FirstOrDefault();
        if (s is not null) return s;
        s = new SiteSetting();
        await repo.AddAsync(s, ct);
        await uow.SaveChangesAsync(ct);
        return s;
    }

    public async Task<SiteSettingsDto> GetPublicAsync(CancellationToken ct) => (await GetOrCreateAsync(ct)).ToPublicDto();
    public async Task<SiteSettingsDto> GetAsync(CancellationToken ct) => (await GetOrCreateAsync(ct)).ToDto();

    public async Task<SiteSettingsDto> UpdateAsync(SiteSettingsDto dto, CancellationToken ct)
    {
        var s = await GetOrCreateAsync(ct);
        s.Apply(dto);
        await uow.SaveChangesAsync(ct);
        return s.ToDto();
    }
}
