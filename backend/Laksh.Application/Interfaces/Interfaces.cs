using System.Linq.Expressions;
using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Domain.Common;
using Laksh.Domain.Entities;

namespace Laksh.Application.Interfaces;

/// <summary>Generic repository. Implementations live in Infrastructure.</summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
}

public interface IServiceRepository : IRepository<Service>
{
    Task<List<Service>> GetOrderedAsync(bool publishedOnly, CancellationToken ct = default);
    Task<Service?> GetBySlugAsync(string slug, bool publishedOnly, CancellationToken ct = default);
}

public interface IProjectRepository : IRepository<Project>
{
    Task<PagedResult<Project>> SearchAsync(ProjectQuery query, bool publicOnly, CancellationToken ct = default);
    Task<Project?> GetBySlugAsync(string slug, bool publicOnly, CancellationToken ct = default);
    Task<Project?> GetWithDetailsAsync(int id, CancellationToken ct = default);
    Task<List<Project>> GetPublishedForSitemapAsync(CancellationToken ct = default);
}

public interface IGalleryRepository : IRepository<GalleryImage>
{
    Task<List<GalleryImage>> GetImagesAsync(string? categorySlug, bool publishedOnly, CancellationToken ct = default);
}

public interface IEnquiryRepository : IRepository<Enquiry>
{
    Task<PagedResult<Enquiry>> SearchAsync(EnquiryQuery query, CancellationToken ct = default);
    Task<List<Enquiry>> ExportAsync(EnquiryQuery query, CancellationToken ct = default);
    Task<Enquiry?> GetWithNotesAsync(int id, CancellationToken ct = default);
    Task<Dictionary<Domain.Enums.EnquiryStatus, int>> CountByStatusAsync(CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public record StoredImage(string Url, string? ThumbnailUrl);

public interface IFileStorageService
{
    /// <summary>Validates, re-encodes, stores the image and generates a thumbnail.</summary>
    Task<StoredImage> SaveImageAsync(Stream content, string originalFileName, long length, string folder, CancellationToken ct = default);
    Task DeleteAsync(string? url, CancellationToken ct = default);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(AdminUser user);
}
