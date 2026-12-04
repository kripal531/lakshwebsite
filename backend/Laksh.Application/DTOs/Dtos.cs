using Laksh.Application.Common;
using Laksh.Domain.Enums;

namespace Laksh.Application.DTOs;

// ---------- Auth ----------
public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, DateTime ExpiresAt, AdminUserDto User);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record AdminUserDto(int Id, string Email, string FullName, string Role, bool IsActive, DateTime? LastLoginAt, DateTime CreatedAt);
public record CreateAdminUserRequest(string Email, string FullName, string Password, AdminRole Role);
public record UpdateAdminUserRequest(string FullName, AdminRole Role, bool IsActive);
public record ResetPasswordRequest(string NewPassword);

// ---------- Services ----------
public record ServiceDto(
    int Id, string Title, string Slug, string ShortDescription, string? Overview,
    IReadOnlyList<string> Scope, IReadOnlyList<string> Process, IReadOnlyList<string> SuitableFor,
    string? ImageUrl, string? Icon, int DisplayOrder, bool IsPublished, bool IsFeatured,
    string? MetaTitle, string? MetaDescription, IReadOnlyList<FaqDto> Faqs, DateTime UpdatedAt);

public class UpsertServiceRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string ShortDescription { get; set; } = string.Empty;
    public string? Overview { get; set; }
    public string? Scope { get; set; }
    public string? Process { get; set; }
    public string? SuitableFor { get; set; }
    public string? ImageUrl { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPublished { get; set; } = true;
    public bool IsFeatured { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
}

public record ReorderRequest(IReadOnlyList<int> OrderedIds);

// ---------- Project categories ----------
public record CategoryDto(int Id, string Name, string Slug, int DisplayOrder, bool IsActive, int ItemCount);
public class UpsertCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

// ---------- Projects ----------
public class ProjectQuery : PagedQuery
{
    public string? Category { get; set; }
    public ProjectStatus? Status { get; set; }
    public bool? Featured { get; set; }
    public bool? Published { get; set; }
    public string? Search { get; set; }
}

public record ProjectImageDto(int Id, string ImageUrl, string? ThumbnailUrl, string AltText, string? Caption, int DisplayOrder);

public record ProjectSummaryDto(
    int Id, string Title, string Slug, string CategoryName, string CategorySlug, string? Location, string Summary,
    string Status, bool IsFeatured, bool IsPublished, bool IsSample, string? CoverImageUrl, string? CoverThumbnailUrl,
    DateOnly? CompletionDate, int ImageCount, DateTime UpdatedAt);

public record ProjectDetailDto(
    int Id, string Title, string Slug, int CategoryId, string CategoryName, string CategorySlug, string? Location,
    string Summary, string? Description, IReadOnlyList<string> Scope, string? ScopeRaw, string? Area,
    DateOnly? StartDate, DateOnly? CompletionDate, string Status, bool IsFeatured, bool IsPublished, bool IsSample,
    string? CoverImageUrl, string? MetaTitle, string? MetaDescription, IReadOnlyList<ProjectImageDto> Images,
    DateTime CreatedAt, DateTime UpdatedAt);

public class UpsertProjectRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public int CategoryId { get; set; }
    public string? Location { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Scope { get; set; }
    public string? Area { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? CompletionDate { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
}

public record UpdateImageMetaRequest(string AltText, string? Caption);
public record SetFlagRequest(bool Value);
public record SetProjectStatusRequest(ProjectStatus Status);

// ---------- Gallery ----------
public record GalleryImageDto(int Id, int? CategoryId, string? CategoryName, string? CategorySlug, string ImageUrl,
    string? ThumbnailUrl, string AltText, string? Caption, int DisplayOrder, bool IsPublished);
public class UpdateGalleryImageRequest
{
    public int? CategoryId { get; set; }
    public string AltText { get; set; } = string.Empty;
    public string? Caption { get; set; }
    public bool IsPublished { get; set; } = true;
}

// ---------- FAQs ----------
public record FaqDto(int Id, string Question, string Answer, string? Category, int? ServiceId, int DisplayOrder, bool IsPublished);
public class UpsertFaqRequest
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int? ServiceId { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPublished { get; set; } = true;
}

// ---------- Testimonials ----------
public record TestimonialDto(int Id, string CustomerName, string Quote, string? Designation, string? ProjectReference,
    int? Rating, bool ConsentConfirmed, bool IsPublished, int DisplayOrder);
public class UpsertTestimonialRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string Quote { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public string? ProjectReference { get; set; }
    public int? Rating { get; set; }
    public bool ConsentConfirmed { get; set; }
    public bool IsPublished { get; set; }
    public int DisplayOrder { get; set; }
}

// ---------- Enquiries ----------
public class CreateEnquiryRequest
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string ProjectType { get; set; } = string.Empty;
    public string ProjectLocation { get; set; } = string.Empty;
    public string? ApproxArea { get; set; }
    public string? BudgetRange { get; set; }
    public string? PreferredContactTime { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool Consent { get; set; }
    /// <summary>Honeypot: must stay empty. Bots tend to fill every field.</summary>
    public string? Website { get; set; }
    /// <summary>Milliseconds the form was open before submit (spam heuristic).</summary>
    public long? ElapsedMs { get; set; }
}

public class EnquiryQuery : PagedQuery
{
    public EnquiryStatus? Status { get; set; }
    public string? ProjectType { get; set; }
    public string? Search { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public record EnquiryNoteDto(int Id, string Note, string? CreatedBy, DateTime CreatedAt);
public record EnquiryListItemDto(int Id, string Name, string Phone, string? Email, string ProjectType,
    string ProjectLocation, string Status, DateTime CreatedAt);
public record EnquiryDetailDto(int Id, string Name, string Phone, string? Email, string ProjectType, string ProjectLocation,
    string? ApproxArea, string? BudgetRange, string? PreferredContactTime, string Description, bool ConsentGiven,
    string Status, DateTime CreatedAt, DateTime UpdatedAt, IReadOnlyList<EnquiryNoteDto> Notes);
public record UpdateEnquiryStatusRequest(EnquiryStatus Status);
public record AddEnquiryNoteRequest(string Note);

// ---------- Site settings ----------
public class SiteSettingsDto
{
    public string BusinessName { get; set; } = string.Empty;
    public string? Tagline { get; set; }
    public string? LogoUrl { get; set; }
    public string? Phone { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? MapEmbedUrl { get; set; }
    public bool ContactDetailsVerified { get; set; }
    public bool AddressVerified { get; set; }
    public string? ServiceAreas { get; set; }
    public string? BusinessHours { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? YouTubeUrl { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? FooterText { get; set; }
    public string? DefaultMetaTitle { get; set; }
    public string? DefaultMetaDescription { get; set; }
    public string? HeroHeadline { get; set; }
    public string? HeroSubheadline { get; set; }
    public string? HeroImageUrl { get; set; }
    public string? IntroText { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhotoUrl { get; set; }
    public string? AboutStory { get; set; }
    public string? Philosophy { get; set; }
    public string? Mission { get; set; }
    public string? Values { get; set; }
    public string? QualityStandards { get; set; }
    public string? CommunicationApproach { get; set; }
    public string? TeamDetails { get; set; }
    public string? PrivacyPolicy { get; set; }
}

// ---------- Dashboard ----------
public record ActivityItem(string Type, string Title, string? Detail, DateTime At, string? Link);
public record DashboardDto(int TotalEnquiries, int NewEnquiries, int InProgressEnquiries, int WonEnquiries,
    int PublishedProjects, int DraftProjects, int PublishedServices, int GalleryImages,
    IReadOnlyList<EnquiryListItemDto> RecentEnquiries, IReadOnlyList<ActivityItem> RecentActivity);

public record UploadResultDto(string Url, string? ThumbnailUrl);
