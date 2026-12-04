using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Laksh.WebApi.Controllers;

public static class Policies
{
    public const string Staff = "Staff";
    public const string AdminOnly = "AdminOnly";
}

[Route("api/admin/auth")]
public class AuthController(AuthService auth) : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<ApiResponse<LoginResponse>>> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        OkData(await auth.LoginAsync(request, ct));

    [HttpPost("logout")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<ApiResponse<object>>> Logout(CancellationToken ct)
    {
        await auth.LogoutAsync(ct);
        return OkMessage("Signed out.");
    }

    [HttpGet("me")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> Me(CancellationToken ct) => OkData(await auth.MeAsync(ct));

    [HttpPost("change-password")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<ApiResponse<object>>> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await auth.ChangePasswordAsync(request, ct);
        return OkMessage("Password changed. Please sign in again.");
    }
}

[Route("api/admin/dashboard")]
[Authorize(Policy = Policies.Staff)]
public class AdminDashboardController(DashboardService svc) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<DashboardDto>>> Get(CancellationToken ct) => OkData(await svc.GetAsync(ct));
}

[Route("api/admin/services")]
[Authorize(Policy = Policies.Staff)]
public class AdminServicesController(ServiceCatalogService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<List<ServiceDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(false, ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<ApiResponse<ServiceDto>>> Get(int id, CancellationToken ct) => OkData(await svc.GetAsync(id, ct));
    [HttpPost] public async Task<ActionResult<ApiResponse<ServiceDto>>> Create([FromBody] UpsertServiceRequest r, CancellationToken ct) => OkData(await svc.CreateAsync(r, ct), "Service created.");
    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<ServiceDto>>> Update(int id, [FromBody] UpsertServiceRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "Service saved.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("Service deleted."); }
    [HttpPut("reorder")] public async Task<ActionResult<ApiResponse<object>>> Reorder([FromBody] ReorderRequest r, CancellationToken ct) { await svc.ReorderAsync(r, ct); return OkMessage("Order saved."); }
}

[Route("api/admin/project-categories")]
[Authorize(Policy = Policies.Staff)]
public class AdminProjectCategoriesController(ProjectCategoryService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<List<CategoryDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(false, ct));
    [HttpPost] public async Task<ActionResult<ApiResponse<CategoryDto>>> Create([FromBody] UpsertCategoryRequest r, CancellationToken ct) => OkData(await svc.CreateAsync(r, ct), "Category created.");
    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(int id, [FromBody] UpsertCategoryRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "Category saved.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("Category deleted."); }
}

[Route("api/admin/projects")]
[Authorize(Policy = Policies.Staff)]
public class AdminProjectsController(ProjectService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<PagedResult<ProjectSummaryDto>>>> List([FromQuery] ProjectQuery q, CancellationToken ct) => OkData(await svc.SearchAsync(q, false, ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<ApiResponse<ProjectDetailDto>>> Get(int id, CancellationToken ct) => OkData(await svc.GetAsync(id, ct));
    [HttpPost] public async Task<ActionResult<ApiResponse<ProjectDetailDto>>> Create([FromBody] UpsertProjectRequest r, CancellationToken ct) => OkData(await svc.CreateAsync(r, ct), "Project created.");
    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<ProjectDetailDto>>> Update(int id, [FromBody] UpsertProjectRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "Project saved.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("Project deleted."); }
    [HttpPatch("{id:int}/publish")] public async Task<ActionResult<ApiResponse<object>>> Publish(int id, [FromBody] SetFlagRequest r, CancellationToken ct) { await svc.SetPublishedAsync(id, r.Value, ct); return OkMessage(r.Value ? "Project published." : "Project unpublished."); }
    [HttpPatch("{id:int}/feature")] public async Task<ActionResult<ApiResponse<object>>> Feature(int id, [FromBody] SetFlagRequest r, CancellationToken ct) { await svc.SetFeaturedAsync(id, r.Value, ct); return OkMessage("Saved."); }
    [HttpPatch("{id:int}/status")] public async Task<ActionResult<ApiResponse<object>>> Status(int id, [FromBody] SetProjectStatusRequest r, CancellationToken ct) { await svc.SetStatusAsync(id, r.Status, ct); return OkMessage("Status updated."); }

    [HttpPost("{id:int}/images")]
    [RequestSizeLimit(80 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 80 * 1024 * 1024)]
    public async Task<ActionResult<ApiResponse<List<ProjectImageDto>>>> Upload(int id, [FromForm] IFormFileCollection files, CancellationToken ct)
    {
        if (files.Count == 0) throw new BusinessRuleException("Please choose at least one image.");
        if (files.Count > 20) throw new BusinessRuleException("Upload at most 20 images at a time.");
        return OkData(await svc.AddImagesAsync(id, Uploads(files), ct), $"{files.Count} image(s) uploaded.");
    }

    [HttpPut("{id:int}/images/{imageId:int}")] public async Task<ActionResult<ApiResponse<ProjectImageDto>>> UpdateImage(int id, int imageId, [FromBody] UpdateImageMetaRequest r, CancellationToken ct) => OkData(await svc.UpdateImageAsync(id, imageId, r, ct), "Image saved.");
    [HttpDelete("{id:int}/images/{imageId:int}")] public async Task<ActionResult<ApiResponse<object>>> DeleteImage(int id, int imageId, CancellationToken ct) { await svc.DeleteImageAsync(id, imageId, ct); return OkMessage("Image deleted."); }
    [HttpPut("{id:int}/images/reorder")] public async Task<ActionResult<ApiResponse<object>>> ReorderImages(int id, [FromBody] ReorderRequest r, CancellationToken ct) { await svc.ReorderImagesAsync(id, r, ct); return OkMessage("Order saved."); }
    [HttpPut("{id:int}/images/{imageId:int}/cover")] public async Task<ActionResult<ApiResponse<object>>> SetCover(int id, int imageId, CancellationToken ct) { await svc.SetCoverAsync(id, imageId, ct); return OkMessage("Cover image set."); }
}

[Route("api/admin/gallery")]
[Authorize(Policy = Policies.Staff)]
public class AdminGalleryController(GalleryService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<List<GalleryImageDto>>>> List([FromQuery] string? category, CancellationToken ct) => OkData(await svc.ListAsync(category, false, ct));

    [HttpPost]
    [RequestSizeLimit(80 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 80 * 1024 * 1024)]
    public async Task<ActionResult<ApiResponse<List<GalleryImageDto>>>> Upload([FromForm] IFormFileCollection files, [FromForm] int? categoryId, CancellationToken ct)
    {
        if (files.Count == 0) throw new BusinessRuleException("Please choose at least one image.");
        if (files.Count > 20) throw new BusinessRuleException("Upload at most 20 images at a time.");
        return OkData(await svc.UploadAsync(categoryId, Uploads(files), ct), $"{files.Count} image(s) uploaded.");
    }

    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<GalleryImageDto>>> Update(int id, [FromBody] UpdateGalleryImageRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "Image saved.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("Image deleted."); }
    [HttpPut("reorder")] public async Task<ActionResult<ApiResponse<object>>> Reorder([FromBody] ReorderRequest r, CancellationToken ct) { await svc.ReorderAsync(r, ct); return OkMessage("Order saved."); }

    [HttpGet("categories")] public async Task<ActionResult<ApiResponse<List<CategoryDto>>>> Categories(CancellationToken ct) => OkData(await svc.ListCategoriesAsync(false, ct));
    [HttpPost("categories")] public async Task<ActionResult<ApiResponse<CategoryDto>>> CreateCategory([FromBody] UpsertCategoryRequest r, CancellationToken ct) => OkData(await svc.CreateCategoryAsync(r, ct), "Category created.");
    [HttpPut("categories/{id:int}")] public async Task<ActionResult<ApiResponse<CategoryDto>>> UpdateCategory(int id, [FromBody] UpsertCategoryRequest r, CancellationToken ct) => OkData(await svc.UpdateCategoryAsync(id, r, ct), "Category saved.");
    [HttpDelete("categories/{id:int}")] public async Task<ActionResult<ApiResponse<object>>> DeleteCategory(int id, CancellationToken ct) { await svc.DeleteCategoryAsync(id, ct); return OkMessage("Category deleted."); }
}

[Route("api/admin/faqs")]
[Authorize(Policy = Policies.Staff)]
public class AdminFaqsController(FaqService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<List<FaqDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(false, ct));
    [HttpPost] public async Task<ActionResult<ApiResponse<FaqDto>>> Create([FromBody] UpsertFaqRequest r, CancellationToken ct) => OkData(await svc.CreateAsync(r, ct), "FAQ created.");
    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<FaqDto>>> Update(int id, [FromBody] UpsertFaqRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "FAQ saved.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("FAQ deleted."); }
}

[Route("api/admin/testimonials")]
[Authorize(Policy = Policies.Staff)]
public class AdminTestimonialsController(TestimonialService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<List<TestimonialDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(false, ct));
    [HttpPost] public async Task<ActionResult<ApiResponse<TestimonialDto>>> Create([FromBody] UpsertTestimonialRequest r, CancellationToken ct) => OkData(await svc.CreateAsync(r, ct), "Testimonial created.");
    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<TestimonialDto>>> Update(int id, [FromBody] UpsertTestimonialRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "Testimonial saved.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("Testimonial deleted."); }
}

[Route("api/admin/enquiries")]
[Authorize(Policy = Policies.Staff)]
public class AdminEnquiriesController(EnquiryService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<PagedResult<EnquiryListItemDto>>>> List([FromQuery] EnquiryQuery q, CancellationToken ct) => OkData(await svc.SearchAsync(q, ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<ApiResponse<EnquiryDetailDto>>> Get(int id, CancellationToken ct) => OkData(await svc.GetAsync(id, ct));
    [HttpPatch("{id:int}/status")] public async Task<ActionResult<ApiResponse<EnquiryDetailDto>>> Status(int id, [FromBody] UpdateEnquiryStatusRequest r, CancellationToken ct) => OkData(await svc.UpdateStatusAsync(id, r.Status, ct), "Status updated.");
    [HttpPost("{id:int}/notes")] public async Task<ActionResult<ApiResponse<EnquiryDetailDto>>> AddNote(int id, [FromBody] AddEnquiryNoteRequest r, CancellationToken ct) => OkData(await svc.AddNoteAsync(id, r.Note, ct), "Note added.");
    [HttpDelete("{id:int}")] public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct) { await svc.DeleteAsync(id, ct); return OkMessage("Enquiry archived."); }

    [HttpGet("export")]
    [Produces("text/csv")]
    public async Task<IActionResult> Export([FromQuery] EnquiryQuery q, CancellationToken ct) =>
        File(await svc.ExportCsvAsync(q, ct), "text/csv", $"enquiries-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
}

[Route("api/admin/site-settings")]
[Authorize(Policy = Policies.Staff)]
public class AdminSiteSettingsController(SiteSettingsService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<SiteSettingsDto>>> Get(CancellationToken ct) => OkData(await svc.GetAsync(ct));

    [HttpPut]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<ApiResponse<SiteSettingsDto>>> Update([FromBody] SiteSettingsDto dto, CancellationToken ct) => OkData(await svc.UpdateAsync(dto, ct), "Settings saved.");
}

/// <summary>Generic single-image upload for settings, services and other content fields.</summary>
[Route("api/admin/uploads")]
[Authorize(Policy = Policies.Staff)]
public class AdminUploadsController(Laksh.Application.Interfaces.IFileStorageService files) : ApiControllerBase
{
    [HttpPost]
    [RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<ActionResult<ApiResponse<UploadResultDto>>> Upload(IFormFile file, [FromQuery] string folder = "content", CancellationToken ct = default)
    {
        if (file is null) throw new BusinessRuleException("Please choose an image.");
        var allowed = new[] { "content", "services", "settings", "about" };
        if (!allowed.Contains(folder)) folder = "content";
        await using var stream = file.OpenReadStream();
        var stored = await files.SaveImageAsync(stream, file.FileName, file.Length, folder, ct);
        return OkData(new UploadResultDto(stored.Url, stored.ThumbnailUrl), "Image uploaded.");
    }
}

[Route("api/admin/users")]
[Authorize(Policy = Policies.AdminOnly)]
public class AdminUsersController(AdminUserService svc) : ApiControllerBase
{
    [HttpGet] public async Task<ActionResult<ApiResponse<List<AdminUserDto>>>> List(CancellationToken ct) => OkData(await svc.ListAsync(ct));
    [HttpPost] public async Task<ActionResult<ApiResponse<AdminUserDto>>> Create([FromBody] CreateAdminUserRequest r, CancellationToken ct) => OkData(await svc.CreateAsync(r, ct), "User created.");
    [HttpPut("{id:int}")] public async Task<ActionResult<ApiResponse<AdminUserDto>>> Update(int id, [FromBody] UpdateAdminUserRequest r, CancellationToken ct) => OkData(await svc.UpdateAsync(id, r, ct), "User saved.");
    [HttpPost("{id:int}/reset-password")] public async Task<ActionResult<ApiResponse<object>>> Reset(int id, [FromBody] ResetPasswordRequest r, CancellationToken ct) { await svc.ResetPasswordAsync(id, r, ct); return OkMessage("Password reset."); }
}
