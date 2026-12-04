using System.Text;
using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Application.Interfaces;
using Laksh.Application.Mapping;
using Laksh.Domain.Entities;
using Laksh.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Laksh.Application.Services;

public class EnquiryService(
    IEnquiryRepository repo, IRepository<EnquiryNote> notes, IUnitOfWork uow, ILogger<EnquiryService> logger)
{
    /// <summary>Minimum time a human needs to fill the form; faster submissions are treated as bots.</summary>
    private const long MinFillTimeMs = 3000;

    public enum SubmitOutcome { Saved, SilentlyDiscarded }

    public async Task<SubmitOutcome> SubmitAsync(CreateEnquiryRequest r, string? ip, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(r.Website) || r.ElapsedMs is < MinFillTimeMs)
        {
            // Respond as if successful so bots get no signal.
            logger.LogWarning("Enquiry discarded by spam heuristics from {Ip}", ip);
            return SubmitOutcome.SilentlyDiscarded;
        }

        var e = new Enquiry
        {
            Name = r.Name.Trim(),
            Phone = r.Phone.Trim(),
            Email = Mappings.Clean(r.Email)?.ToLowerInvariant(),
            ProjectType = r.ProjectType.Trim(),
            ProjectLocation = r.ProjectLocation.Trim(),
            ApproxArea = Mappings.Clean(r.ApproxArea),
            BudgetRange = Mappings.Clean(r.BudgetRange),
            PreferredContactTime = Mappings.Clean(r.PreferredContactTime),
            Description = r.Description.Trim(),
            ConsentGiven = r.Consent,
            IpAddress = ip,
            Status = EnquiryStatus.New
        };
        await repo.AddAsync(e, ct);
        await uow.SaveChangesAsync(ct);
        logger.LogInformation("New enquiry {EnquiryId} received ({ProjectType})", e.Id, e.ProjectType);
        return SubmitOutcome.Saved;
    }

    public async Task<PagedResult<EnquiryListItemDto>> SearchAsync(EnquiryQuery q, CancellationToken ct) =>
        (await repo.SearchAsync(q, ct)).Map(e => e.ToListDto());

    public async Task<EnquiryDetailDto> GetAsync(int id, CancellationToken ct) =>
        (await repo.GetWithNotesAsync(id, ct) ?? throw new NotFoundException("Enquiry not found.")).ToDetailDto();

    public async Task<EnquiryDetailDto> UpdateStatusAsync(int id, EnquiryStatus status, CancellationToken ct)
    {
        var e = await repo.GetWithNotesAsync(id, ct) ?? throw new NotFoundException("Enquiry not found.");
        if (e.Status != status)
        {
            var old = e.Status;
            e.Status = status;
            e.Notes.Add(new EnquiryNote { EnquiryId = id, Note = $"Status changed from {Label(old)} to {Label(status)}." });
        }
        await uow.SaveChangesAsync(ct);
        return e.ToDetailDto();
    }

    public async Task<EnquiryDetailDto> AddNoteAsync(int id, string note, CancellationToken ct)
    {
        if (!await repo.AnyAsync(e => e.Id == id, ct)) throw new NotFoundException("Enquiry not found.");
        await notes.AddAsync(new EnquiryNote { EnquiryId = id, Note = note.Trim() }, ct);
        await uow.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var e = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException("Enquiry not found.");
        e.IsDeleted = true;
        e.DeletedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);
    }

    public async Task<byte[]> ExportCsvAsync(EnquiryQuery q, CancellationToken ct)
    {
        var rows = await repo.ExportAsync(q, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Id,Received (UTC),Status,Name,Phone,Email,Project Type,Location,Approx Area,Budget,Preferred Contact Time,Description");
        foreach (var e in rows)
        {
            sb.AppendJoin(',', new[]
            {
                e.Id.ToString(), e.CreatedAt.ToString("yyyy-MM-dd HH:mm"), Label(e.Status), Csv(e.Name), Csv(e.Phone),
                Csv(e.Email), Csv(e.ProjectType), Csv(e.ProjectLocation), Csv(e.ApproxArea), Csv(e.BudgetRange),
                Csv(e.PreferredContactTime), Csv(e.Description)
            });
            sb.AppendLine();
        }
        // UTF-8 BOM so Excel opens Hindi/Unicode text correctly.
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public static string Label(EnquiryStatus s) => s switch
    {
        EnquiryStatus.SiteVisit => "Site Visit",
        EnquiryStatus.EstimateSent => "Estimate Sent",
        _ => s.ToString()
    };

    /// <summary>Quotes a CSV cell and neutralises spreadsheet formula injection.</summary>
    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var v = value.Replace("\r", " ").Replace("\n", " ");
        var isPhone = System.Text.RegularExpressions.Regex.IsMatch(v, @"^\+[0-9\s\-()]+$");
        if (!isPhone && v[0] is '=' or '+' or '-' or '@' or '\t') v = "'" + v;
        return $"\"{v.Replace("\"", "\"\"")}\"";
    }
}

public class DashboardService(
    IEnquiryRepository enquiries, IProjectRepository projects, IRepository<Service> services,
    IRepository<GalleryImage> gallery)
{
    public async Task<DashboardDto> GetAsync(CancellationToken ct)
    {
        var byStatus = await enquiries.CountByStatusAsync(ct);
        int C(EnquiryStatus s) => byStatus.GetValueOrDefault(s);
        var total = byStatus.Values.Sum();
        var inProgress = C(EnquiryStatus.Contacted) + C(EnquiryStatus.SiteVisit) + C(EnquiryStatus.EstimateSent);

        var recentEnq = (await enquiries.SearchAsync(new EnquiryQuery { Page = 1, PageSize = 6 }, ct)).Items;
        var recentProjects = (await projects.SearchAsync(new ProjectQuery { Page = 1, PageSize = 5, Sort = "updated" }, false, ct)).Items;

        var activity = recentEnq.Select(e => new ActivityItem("enquiry", $"Enquiry from {e.Name}", e.ProjectType, e.CreatedAt, $"/admin/enquiries/{e.Id}"))
            .Concat(recentProjects.Select(p => new ActivityItem("project", $"Project updated: {p.Title}", p.Status.ToString(), p.UpdatedAt, $"/admin/projects/{p.Id}")))
            .OrderByDescending(a => a.At).Take(8).ToList();

        return new DashboardDto(
            total, C(EnquiryStatus.New), inProgress, C(EnquiryStatus.Won),
            await projects.CountAsync(p => p.IsPublished, ct),
            await projects.CountAsync(p => p.Status == ProjectStatus.Draft || !p.IsPublished, ct),
            await services.CountAsync(s => s.IsPublished, ct),
            await gallery.CountAsync(null, ct),
            recentEnq.Select(e => e.ToListDto()).ToList(), activity);
    }
}

public class SitemapService(IServiceRepository services, IProjectRepository projects)
{
    public async Task<string> BuildAsync(string baseUrl, CancellationToken ct)
    {
        baseUrl = baseUrl.TrimEnd('/');
        var urls = new List<(string Loc, DateTime? Mod, string Priority)>
        {
            ("/", null, "1.0"), ("/about", null, "0.7"), ("/services", null, "0.9"), ("/projects", null, "0.9"),
            ("/gallery", null, "0.6"), ("/faqs", null, "0.5"), ("/contact", null, "0.8")
        };
        urls.AddRange((await services.GetOrderedAsync(true, ct)).Select(s => ($"/services/{s.Slug}", (DateTime?)s.UpdatedAt, "0.8")));
        urls.AddRange((await projects.GetPublishedForSitemapAsync(ct)).Select(p => ($"/projects/{p.Slug}", (DateTime?)p.UpdatedAt, "0.7")));

        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
        foreach (var (loc, mod, pr) in urls)
        {
            sb.Append("  <url><loc>").Append(System.Security.SecurityElement.Escape(baseUrl + loc)).Append("</loc>");
            if (mod.HasValue) sb.Append("<lastmod>").Append(mod.Value.ToString("yyyy-MM-dd")).Append("</lastmod>");
            sb.Append("<priority>").Append(pr).AppendLine("</priority></url>");
        }
        sb.AppendLine("</urlset>");
        return sb.ToString();
    }
}
