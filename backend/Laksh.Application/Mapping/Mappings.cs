using Laksh.Application.DTOs;
using Laksh.Domain.Entities;

namespace Laksh.Application.Mapping;

/// <summary>Explicit, compile-time-checked entity ↔ DTO mapping.</summary>
public static class Mappings
{
    public static IReadOnlyList<string> SplitLines(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? Array.Empty<string>()
            : value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static FaqDto ToDto(this Faq f) =>
        new(f.Id, f.Question, f.Answer, f.Category, f.ServiceId, f.DisplayOrder, f.IsPublished);

    public static ServiceDto ToDto(this Service s, bool publishedFaqsOnly = true) => new(
        s.Id, s.Title, s.Slug, s.ShortDescription, s.Overview,
        SplitLines(s.Scope), SplitLines(s.Process), SplitLines(s.SuitableFor),
        s.ImageUrl, s.Icon, s.DisplayOrder, s.IsPublished, s.IsFeatured, s.MetaTitle, s.MetaDescription,
        s.Faqs.Where(f => !publishedFaqsOnly || f.IsPublished).OrderBy(f => f.DisplayOrder).Select(ToDto).ToList(),
        s.UpdatedAt);

    public static void Apply(this Service s, UpsertServiceRequest r, string slug)
    {
        s.Title = r.Title.Trim();
        s.Slug = slug;
        s.ShortDescription = r.ShortDescription.Trim();
        s.Overview = Clean(r.Overview);
        s.Scope = Clean(r.Scope);
        s.Process = Clean(r.Process);
        s.SuitableFor = Clean(r.SuitableFor);
        s.ImageUrl = Clean(r.ImageUrl);
        s.Icon = Clean(r.Icon);
        s.DisplayOrder = r.DisplayOrder;
        s.IsPublished = r.IsPublished;
        s.IsFeatured = r.IsFeatured;
        s.MetaTitle = Clean(r.MetaTitle);
        s.MetaDescription = Clean(r.MetaDescription);
    }

    public static ProjectImageDto ToDto(this ProjectImage i) =>
        new(i.Id, i.ImageUrl, i.ThumbnailUrl, i.AltText, i.Caption, i.DisplayOrder);

    public static ProjectSummaryDto ToSummaryDto(this Project p)
    {
        var first = p.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault();
        var cover = p.CoverImageUrl ?? first?.ImageUrl;
        var thumb = p.CoverImageUrl is not null
            ? p.Images.FirstOrDefault(i => i.ImageUrl == p.CoverImageUrl)?.ThumbnailUrl ?? p.CoverImageUrl
            : first?.ThumbnailUrl;
        return new ProjectSummaryDto(p.Id, p.Title, p.Slug, p.Category?.Name ?? "", p.Category?.Slug ?? "",
            p.Location, p.Summary, p.Status.ToString(), p.IsFeatured, p.IsPublished, p.IsSample, cover, thumb,
            p.CompletionDate, p.Images.Count, p.UpdatedAt);
    }

    public static ProjectDetailDto ToDetailDto(this Project p) => new(
        p.Id, p.Title, p.Slug, p.CategoryId, p.Category?.Name ?? "", p.Category?.Slug ?? "", p.Location,
        p.Summary, p.Description, SplitLines(p.Scope), p.Scope, p.Area, p.StartDate, p.CompletionDate,
        p.Status.ToString(), p.IsFeatured, p.IsPublished, p.IsSample,
        p.CoverImageUrl ?? p.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
        p.MetaTitle, p.MetaDescription,
        p.Images.OrderBy(i => i.DisplayOrder).Select(ToDto).ToList(), p.CreatedAt, p.UpdatedAt);

    public static void Apply(this Project p, UpsertProjectRequest r, string slug)
    {
        p.Title = r.Title.Trim();
        p.Slug = slug;
        p.CategoryId = r.CategoryId;
        p.Location = Clean(r.Location);
        p.Summary = r.Summary.Trim();
        p.Description = Clean(r.Description);
        p.Scope = Clean(r.Scope);
        p.Area = Clean(r.Area);
        p.StartDate = r.StartDate;
        p.CompletionDate = r.CompletionDate;
        p.Status = r.Status;
        p.IsFeatured = r.IsFeatured;
        p.IsPublished = r.IsPublished && r.Status != Domain.Enums.ProjectStatus.Draft
                                       && r.Status != Domain.Enums.ProjectStatus.Archived;
        p.CoverImageUrl = Clean(r.CoverImageUrl);
        p.MetaTitle = Clean(r.MetaTitle);
        p.MetaDescription = Clean(r.MetaDescription);
    }

    public static GalleryImageDto ToDto(this GalleryImage g) => new(g.Id, g.CategoryId, g.Category?.Name,
        g.Category?.Slug, g.ImageUrl, g.ThumbnailUrl, g.AltText, g.Caption, g.DisplayOrder, g.IsPublished);

    public static TestimonialDto ToDto(this Testimonial t) => new(t.Id, t.CustomerName, t.Quote, t.Designation,
        t.ProjectReference, t.Rating, t.ConsentConfirmed, t.IsPublished, t.DisplayOrder);

    public static EnquiryListItemDto ToListDto(this Enquiry e) => new(e.Id, e.Name, e.Phone, e.Email,
        e.ProjectType, e.ProjectLocation, e.Status.ToString(), e.CreatedAt);

    public static EnquiryDetailDto ToDetailDto(this Enquiry e) => new(e.Id, e.Name, e.Phone, e.Email, e.ProjectType,
        e.ProjectLocation, e.ApproxArea, e.BudgetRange, e.PreferredContactTime, e.Description, e.ConsentGiven,
        e.Status.ToString(), e.CreatedAt, e.UpdatedAt,
        e.Notes.OrderByDescending(n => n.CreatedAt).Select(n => new EnquiryNoteDto(n.Id, n.Note, n.CreatedBy, n.CreatedAt)).ToList());

    public static AdminUserDto ToDto(this AdminUser u) =>
        new(u.Id, u.Email, u.FullName, u.Role.ToString(), u.IsActive, u.LastLoginAt, u.CreatedAt);

    public static SiteSettingsDto ToDto(this SiteSetting s) => new()
    {
        BusinessName = s.BusinessName, Tagline = s.Tagline, LogoUrl = s.LogoUrl, Phone = s.Phone,
        WhatsAppNumber = s.WhatsAppNumber, Email = s.Email, Address = s.Address, MapEmbedUrl = s.MapEmbedUrl,
        ContactDetailsVerified = s.ContactDetailsVerified, AddressVerified = s.AddressVerified,
        ServiceAreas = s.ServiceAreas, BusinessHours = s.BusinessHours, FacebookUrl = s.FacebookUrl,
        InstagramUrl = s.InstagramUrl, YouTubeUrl = s.YouTubeUrl, LinkedInUrl = s.LinkedInUrl,
        FooterText = s.FooterText, DefaultMetaTitle = s.DefaultMetaTitle, DefaultMetaDescription = s.DefaultMetaDescription,
        HeroHeadline = s.HeroHeadline, HeroSubheadline = s.HeroSubheadline, HeroImageUrl = s.HeroImageUrl,
        IntroText = s.IntroText, OwnerName = s.OwnerName, OwnerPhotoUrl = s.OwnerPhotoUrl, AboutStory = s.AboutStory,
        Philosophy = s.Philosophy, Mission = s.Mission, Values = s.Values, QualityStandards = s.QualityStandards,
        CommunicationApproach = s.CommunicationApproach, TeamDetails = s.TeamDetails, PrivacyPolicy = s.PrivacyPolicy
    };

    /// <summary>Public view: unverified contact details and address are never exposed.</summary>
    public static SiteSettingsDto ToPublicDto(this SiteSetting s)
    {
        var dto = s.ToDto();
        if (!s.ContactDetailsVerified)
        {
            dto.Phone = null;
            dto.WhatsAppNumber = null;
            dto.Email = null;
        }
        if (!s.AddressVerified)
        {
            dto.Address = null;
            dto.MapEmbedUrl = null;
        }
        return dto;
    }

    public static void Apply(this SiteSetting s, SiteSettingsDto d)
    {
        s.BusinessName = d.BusinessName.Trim();
        s.Tagline = Clean(d.Tagline); s.LogoUrl = Clean(d.LogoUrl); s.Phone = Clean(d.Phone);
        s.WhatsAppNumber = Clean(d.WhatsAppNumber); s.Email = Clean(d.Email); s.Address = Clean(d.Address);
        s.MapEmbedUrl = Clean(d.MapEmbedUrl); s.ContactDetailsVerified = d.ContactDetailsVerified;
        s.AddressVerified = d.AddressVerified; s.ServiceAreas = Clean(d.ServiceAreas);
        s.BusinessHours = Clean(d.BusinessHours); s.FacebookUrl = Clean(d.FacebookUrl);
        s.InstagramUrl = Clean(d.InstagramUrl); s.YouTubeUrl = Clean(d.YouTubeUrl); s.LinkedInUrl = Clean(d.LinkedInUrl);
        s.FooterText = Clean(d.FooterText); s.DefaultMetaTitle = Clean(d.DefaultMetaTitle);
        s.DefaultMetaDescription = Clean(d.DefaultMetaDescription); s.HeroHeadline = Clean(d.HeroHeadline);
        s.HeroSubheadline = Clean(d.HeroSubheadline); s.HeroImageUrl = Clean(d.HeroImageUrl);
        s.IntroText = Clean(d.IntroText); s.OwnerName = Clean(d.OwnerName); s.OwnerPhotoUrl = Clean(d.OwnerPhotoUrl);
        s.AboutStory = Clean(d.AboutStory); s.Philosophy = Clean(d.Philosophy); s.Mission = Clean(d.Mission);
        s.Values = Clean(d.Values); s.QualityStandards = Clean(d.QualityStandards);
        s.CommunicationApproach = Clean(d.CommunicationApproach); s.TeamDetails = Clean(d.TeamDetails);
        s.PrivacyPolicy = Clean(d.PrivacyPolicy);
    }
}
