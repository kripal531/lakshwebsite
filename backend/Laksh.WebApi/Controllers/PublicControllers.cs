using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Laksh.WebApi.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<ApiResponse<T>> OkData<T>(T data, string? message = null) => Ok(ApiResponse<T>.Ok(data, message));
    protected ActionResult<ApiResponse<object>> OkMessage(string message) => Ok(ApiResponse<object>.Ok(new { }, message));

    protected IEnumerable<(Stream, string, long)> Uploads(IFormFileCollection files) =>
        files.Select(f => (f.OpenReadStream(), f.FileName, f.Length));
}

[Route("api/services")]
public class ServicesController(ServiceCatalogService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ServiceDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(true, ct));

    [HttpGet("{slug}")]
    public async Task<ActionResult<ApiResponse<ServiceDto>>> Get(string slug, CancellationToken ct) => OkData(await svc.GetBySlugAsync(slug, ct));
}

[Route("api/projects")]
public class ProjectsController(ProjectService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ProjectSummaryDto>>>> List([FromQuery] ProjectQuery q, CancellationToken ct) =>
        OkData(await svc.SearchAsync(q, true, ct));

    [HttpGet("{slug}")]
    public async Task<ActionResult<ApiResponse<ProjectDetailDto>>> Get(string slug, CancellationToken ct) => OkData(await svc.GetBySlugAsync(slug, ct));
}

[Route("api/project-categories")]
public class ProjectCategoriesController(ProjectCategoryService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<CategoryDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(true, ct));
}

[Route("api/gallery")]
public class GalleryController(GalleryService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<GalleryImageDto>>>> List([FromQuery] string? category, CancellationToken ct) =>
        OkData(await svc.ListAsync(category, true, ct));

    [HttpGet("categories")]
    public async Task<ActionResult<ApiResponse<List<CategoryDto>>>> Categories(CancellationToken ct) =>
        OkData(await svc.ListCategoriesAsync(true, ct));
}

[Route("api/faqs")]
public class FaqsController(FaqService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<FaqDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(true, ct));
}

[Route("api/testimonials")]
public class TestimonialsController(TestimonialService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<TestimonialDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(true, ct));
}

[Route("api/site-settings")]
public class SiteSettingsController(SiteSettingsService svc) : ApiControllerBase
{
    [HttpGet("public")]
    public async Task<ActionResult<ApiResponse<SiteSettingsDto>>> Public(CancellationToken ct) => OkData(await svc.GetPublicAsync(ct));
}

[Route("api/enquiries")]
public class EnquiriesController(EnquiryService svc) : ApiControllerBase
{
    [HttpPost]
    [EnableRateLimiting("enquiry")]
    public async Task<ActionResult<ApiResponse<object>>> Create([FromBody] CreateEnquiryRequest request, CancellationToken ct)
    {
        await svc.SubmitAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        return OkMessage("Thank you. Your enquiry has been received and we will contact you soon.");
    }
}

[ApiExplorerSettings(IgnoreApi = true)]
public class SeoController(SitemapService sitemap, IConfiguration config) : ControllerBase
{
    [HttpGet("/sitemap.xml")]
    [OutputCache(Duration = 3600)]
    public async Task<ContentResult> Sitemap(CancellationToken ct)
    {
        var baseUrl = config["App:PublicSiteUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl)) baseUrl = Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL");
        if (string.IsNullOrWhiteSpace(baseUrl)) baseUrl = $"{Request.Scheme}://{Request.Host}";
        return Content(await sitemap.BuildAsync(baseUrl, ct), "application/xml");
    }
}
