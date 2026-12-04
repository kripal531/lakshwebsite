using FluentValidation;
using Laksh.Application.DTOs;

namespace Laksh.Application.Validators;

internal static class Rules
{
    public static bool BeSafeUrl(string? url) =>
        string.IsNullOrWhiteSpace(url) || url.StartsWith('/') ||
        (Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp));

    public static bool BeValidSlug(string? slug) =>
        string.IsNullOrWhiteSpace(slug) || System.Text.RegularExpressions.Regex.IsMatch(slug, "^[a-z0-9]+(?:-[a-z0-9]+)*$");
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(200);
    }
}

public class PasswordPolicy
{
    public static void Apply<T>(IRuleBuilder<T, string> rule) => rule
        .NotEmpty()
        .MinimumLength(10).WithMessage("Password must be at least 10 characters.")
        .MaximumLength(128)
        .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
        .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
        .Matches("[0-9]").WithMessage("Password must contain a number.");
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        PasswordPolicy.Apply(RuleFor(x => x.NewPassword));
        RuleFor(x => x.NewPassword).NotEqual(x => x.CurrentPassword).WithMessage("New password must be different.");
    }
}

public class CreateAdminUserRequestValidator : AbstractValidator<CreateAdminUserRequest>
{
    public CreateAdminUserRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        PasswordPolicy.Apply(RuleFor(x => x.Password));
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class UpdateAdminUserRequestValidator : AbstractValidator<UpdateAdminUserRequest>
{
    public UpdateAdminUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator() => PasswordPolicy.Apply(RuleFor(x => x.NewPassword));
}

public class UpsertServiceRequestValidator : AbstractValidator<UpsertServiceRequest>
{
    public UpsertServiceRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Slug).MaximumLength(150).Must(Rules.BeValidSlug).WithMessage("Slug may contain only lowercase letters, numbers and hyphens.");
        RuleFor(x => x.ShortDescription).NotEmpty().MaximumLength(400);
        RuleFor(x => x.Overview).MaximumLength(5000);
        RuleFor(x => x.Scope).MaximumLength(4000);
        RuleFor(x => x.Process).MaximumLength(4000);
        RuleFor(x => x.SuitableFor).MaximumLength(2000);
        RuleFor(x => x.ImageUrl).MaximumLength(500).Must(Rules.BeSafeUrl).WithMessage("Invalid image URL.");
        RuleFor(x => x.Icon).MaximumLength(50);
        RuleFor(x => x.MetaTitle).MaximumLength(70);
        RuleFor(x => x.MetaDescription).MaximumLength(170);
    }
}

public class UpsertCategoryRequestValidator : AbstractValidator<UpsertCategoryRequest>
{
    public UpsertCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Slug).MaximumLength(100).Must(Rules.BeValidSlug).WithMessage("Invalid slug.");
    }
}

public class UpsertProjectRequestValidator : AbstractValidator<UpsertProjectRequest>
{
    public UpsertProjectRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Slug).MaximumLength(200).Must(Rules.BeValidSlug).WithMessage("Invalid slug.");
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Please choose a category.");
        RuleFor(x => x.Location).MaximumLength(200);
        RuleFor(x => x.Summary).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Description).MaximumLength(10000);
        RuleFor(x => x.Scope).MaximumLength(4000);
        RuleFor(x => x.Area).MaximumLength(100);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.CompletionDate).GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.CompletionDate.HasValue)
            .WithMessage("Completion date cannot be before start date.");
        RuleFor(x => x.CoverImageUrl).MaximumLength(500).Must(Rules.BeSafeUrl);
        RuleFor(x => x.MetaTitle).MaximumLength(70);
        RuleFor(x => x.MetaDescription).MaximumLength(170);
    }
}

public class UpdateImageMetaRequestValidator : AbstractValidator<UpdateImageMetaRequest>
{
    public UpdateImageMetaRequestValidator()
    {
        RuleFor(x => x.AltText).NotEmpty().WithMessage("Alt text is required for accessibility.").MaximumLength(250);
        RuleFor(x => x.Caption).MaximumLength(300);
    }
}

public class UpdateGalleryImageRequestValidator : AbstractValidator<UpdateGalleryImageRequest>
{
    public UpdateGalleryImageRequestValidator()
    {
        RuleFor(x => x.AltText).NotEmpty().WithMessage("Alt text is required for accessibility.").MaximumLength(250);
        RuleFor(x => x.Caption).MaximumLength(300);
    }
}

public class UpsertFaqRequestValidator : AbstractValidator<UpsertFaqRequest>
{
    public UpsertFaqRequestValidator()
    {
        RuleFor(x => x.Question).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Answer).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Category).MaximumLength(100);
    }
}

public class UpsertTestimonialRequestValidator : AbstractValidator<UpsertTestimonialRequest>
{
    public UpsertTestimonialRequestValidator()
    {
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Quote).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.Designation).MaximumLength(150);
        RuleFor(x => x.ProjectReference).MaximumLength(200);
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).When(x => x.Rating.HasValue);
        RuleFor(x => x.IsPublished).Equal(false).When(x => !x.ConsentConfirmed)
            .WithMessage("A testimonial can only be published after customer consent is confirmed.");
    }
}

public class CreateEnquiryRequestValidator : AbstractValidator<CreateEnquiryRequest>
{
    public CreateEnquiryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Please enter your name.").MaximumLength(150);
        RuleFor(x => x.Phone).NotEmpty().WithMessage("Please enter your phone number.")
            .Matches(@"^[+]?[0-9\s\-()]{7,20}$").WithMessage("Please enter a valid phone number.");
        RuleFor(x => x.Email).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Please enter a valid email address.");
        RuleFor(x => x.ProjectType).NotEmpty().WithMessage("Please select a project type.").MaximumLength(100);
        RuleFor(x => x.ProjectLocation).NotEmpty().WithMessage("Please enter the project location.").MaximumLength(200);
        RuleFor(x => x.ApproxArea).MaximumLength(100);
        RuleFor(x => x.BudgetRange).MaximumLength(100);
        RuleFor(x => x.PreferredContactTime).MaximumLength(100);
        RuleFor(x => x.Description).NotEmpty().WithMessage("Please describe your project.")
            .MinimumLength(10).WithMessage("Please add a little more detail (at least 10 characters).")
            .MaximumLength(4000);
        RuleFor(x => x.Consent).Equal(true).WithMessage("Please confirm consent so we can contact you.");
    }
}

public class AddEnquiryNoteRequestValidator : AbstractValidator<AddEnquiryNoteRequest>
{
    public AddEnquiryNoteRequestValidator() => RuleFor(x => x.Note).NotEmpty().MaximumLength(2000);
}

public class UpdateEnquiryStatusRequestValidator : AbstractValidator<UpdateEnquiryStatusRequest>
{
    public UpdateEnquiryStatusRequestValidator() => RuleFor(x => x.Status).IsInEnum();
}

public class SiteSettingsDtoValidator : AbstractValidator<SiteSettingsDto>
{
    public SiteSettingsDtoValidator()
    {
        RuleFor(x => x.BusinessName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).Matches(@"^[+]?[0-9\s\-()]{7,20}$").When(x => !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("Invalid phone number.");
        RuleFor(x => x.WhatsAppNumber).Matches(@"^[+]?[0-9]{7,15}$").When(x => !string.IsNullOrWhiteSpace(x.WhatsAppNumber))
            .WithMessage("WhatsApp number must contain digits only, with country code (e.g. 919999999999).");
        RuleFor(x => x.MapEmbedUrl).Must(u => string.IsNullOrWhiteSpace(u) || u.StartsWith("https://www.google.com/maps/embed"))
            .WithMessage("Map URL must be a Google Maps embed URL (https://www.google.com/maps/embed?...).");
        foreach (var url in new System.Linq.Expressions.Expression<Func<SiteSettingsDto, string?>>[] { x => x.FacebookUrl, x => x.InstagramUrl, x => x.YouTubeUrl, x => x.LinkedInUrl, x => x.LogoUrl, x => x.HeroImageUrl, x => x.OwnerPhotoUrl })
            RuleFor(url).Must(Rules.BeSafeUrl).WithMessage("Invalid URL.");
        RuleFor(x => x.DefaultMetaTitle).MaximumLength(70);
        RuleFor(x => x.DefaultMetaDescription).MaximumLength(170);
    }
}
