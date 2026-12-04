using Laksh.Domain.Common;
using Laksh.Domain.Enums;

namespace Laksh.Domain.Entities;

public class AdminUser : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public AdminRole Role { get; set; } = AdminRole.Admin;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndAt { get; set; }
    /// <summary>Changes on password change / logout to invalidate previously issued tokens.</summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
}

public class Service : BaseEntity, ISeoEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string? Overview { get; set; }
    /// <summary>Newline-separated scope items.</summary>
    public string? Scope { get; set; }
    /// <summary>Newline-separated process steps.</summary>
    public string? Process { get; set; }
    /// <summary>Newline-separated suitable project types.</summary>
    public string? SuitableFor { get; set; }
    public string? ImageUrl { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPublished { get; set; } = true;
    public bool IsFeatured { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public ICollection<Faq> Faqs { get; set; } = new List<Faq>();
}

public class ProjectCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}

public class Project : BaseEntity, ISoftDeletable, ISeoEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public ProjectCategory? Category { get; set; }
    public string? Location { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>Newline-separated scope items.</summary>
    public string? Scope { get; set; }
    public string? Area { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? CompletionDate { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; }
    /// <summary>Marks demo content so it is never mistaken for a real completed project.</summary>
    public bool IsSample { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public ICollection<ProjectImage> Images { get; set; } = new List<ProjectImage>();
}

public class ProjectImage : BaseEntity
{
    public int ProjectId { get; set; }
    public Project? Project { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string AltText { get; set; } = string.Empty;
    public string? Caption { get; set; }
    public int DisplayOrder { get; set; }
}

public class GalleryCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<GalleryImage> Images { get; set; } = new List<GalleryImage>();
}

public class GalleryImage : BaseEntity
{
    public int? CategoryId { get; set; }
    public GalleryCategory? Category { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string AltText { get; set; } = string.Empty;
    public string? Caption { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPublished { get; set; } = true;
}

public class Enquiry : BaseEntity, ISoftDeletable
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
    public bool ConsentGiven { get; set; }
    public EnquiryStatus Status { get; set; } = EnquiryStatus.New;
    public string? IpAddress { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public ICollection<EnquiryNote> Notes { get; set; } = new List<EnquiryNote>();
}

public class EnquiryNote : BaseEntity
{
    public int EnquiryId { get; set; }
    public Enquiry? Enquiry { get; set; }
    public string Note { get; set; } = string.Empty;
}

public class Testimonial : BaseEntity
{
    public string CustomerName { get; set; } = string.Empty;
    public string Quote { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public string? ProjectReference { get; set; }
    public int? Rating { get; set; }
    /// <summary>Must be true before a testimonial can be published.</summary>
    public bool ConsentConfirmed { get; set; }
    public bool IsPublished { get; set; }
    public int DisplayOrder { get; set; }
}

public class Faq : BaseEntity
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int? ServiceId { get; set; }
    public Service? Service { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPublished { get; set; } = true;
}

/// <summary>Single-row table holding all editable business/site settings.</summary>
public class SiteSetting : BaseEntity
{
    public string BusinessName { get; set; } = "Laksh Suthar";
    public string? Tagline { get; set; }
    public string? LogoUrl { get; set; }
    public string? Phone { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? MapEmbedUrl { get; set; }
    public bool ContactDetailsVerified { get; set; }
    public bool AddressVerified { get; set; }
    /// <summary>Newline-separated service areas.</summary>
    public string? ServiceAreas { get; set; }
    public string? BusinessHours { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? YouTubeUrl { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? FooterText { get; set; }
    public string? DefaultMetaTitle { get; set; }
    public string? DefaultMetaDescription { get; set; }

    // Editable home / about content
    public string? HeroHeadline { get; set; }
    public string? HeroSubheadline { get; set; }
    public string? HeroImageUrl { get; set; }
    public string? IntroText { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhotoUrl { get; set; }
    public string? AboutStory { get; set; }
    public string? Philosophy { get; set; }
    public string? Mission { get; set; }
    /// <summary>Newline-separated values.</summary>
    public string? Values { get; set; }
    public string? QualityStandards { get; set; }
    public string? CommunicationApproach { get; set; }
    public string? TeamDetails { get; set; }
    public string? PrivacyPolicy { get; set; }
}
