using Laksh.Domain.Entities;
using Laksh.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Laksh.Infrastructure.Persistence;

/// <summary>
/// Seeds only safe starter content. Per the project brief it never creates testimonials or
/// completed projects. Optional sample projects are flagged IsSample and labelled in the UI.
/// </summary>
public class DbSeeder(LakshDbContext db, IPasswordHasher<AdminUser> hasher, IConfiguration config, ILogger<DbSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        await SeedAdminAsync(ct);

        if (!await db.SiteSettings.AnyAsync(ct))
        {
            db.SiteSettings.Add(new SiteSetting
            {
                BusinessName = "Laksh Suthar",
                Tagline = "Contractor & Builder · Dungarpur, Rajasthan",
                OwnerName = "Laksh Suthar",
                ServiceAreas = "Dungarpur",
                HeroHeadline = "Building Spaces. Creating Lasting Value.",
                HeroSubheadline = "Thoughtful construction, dependable execution, and quality-focused building solutions in Dungarpur, Rajasthan.",
                IntroText = "Laksh Suthar works with clients to turn construction plans into well-executed spaces. From the first discussion to the finishing details, the focus is on clear communication, careful planning, and workmanship that respects the project.",
                AboutStory = "[Draft — to be reviewed by the owner] Laksh Suthar is a contractor and builder based in Dungarpur, Rajasthan, working with homeowners, landowners and businesses on residential, commercial and renovation projects.",
                Philosophy = "Every project starts with listening. We take time to understand how a space will be used, plan the work carefully, and keep clients informed at each stage so there are no surprises.",
                Mission = "To deliver well-built, lasting spaces through careful planning, honest communication and attention to detail.",
                Values = "Transparency — clear scope, clear communication\nQuality — careful workmanship at every stage\nSafety — a responsible, well-managed site\nRespect — for the client, the budget and the timeline",
                QualityStandards = "Material selection is discussed with the client, work is checked at each stage, and finishing details receive the same attention as the structure.",
                CommunicationApproach = "Clients receive regular updates on progress, and any change in scope or cost is discussed before it happens.",
                FooterText = "Contractor & builder serving Dungarpur, Rajasthan.",
                DefaultMetaTitle = "Laksh Suthar | Contractor & Builder in Dungarpur",
                DefaultMetaDescription = "Residential, commercial, renovation and turnkey construction in Dungarpur, Rajasthan. Discuss your project with Laksh Suthar.",
                PrivacyPolicy = "[Draft — to be reviewed by the owner] Information you submit through the enquiry form (name, phone, email and project details) is used only to respond to your enquiry and discuss your project. It is not sold or shared with third parties for marketing."
            });
        }

        if (!await db.Services.AnyAsync(ct)) db.Services.AddRange(StarterServices());

        if (!await db.ProjectCategories.AnyAsync(ct))
        {
            db.ProjectCategories.AddRange(
                new ProjectCategory { Name = "Residential", Slug = "residential", DisplayOrder = 1 },
                new ProjectCategory { Name = "Commercial", Slug = "commercial", DisplayOrder = 2 },
                new ProjectCategory { Name = "Renovation", Slug = "renovation", DisplayOrder = 3 },
                new ProjectCategory { Name = "Interior / Exterior", Slug = "interior-exterior", DisplayOrder = 4 });
        }

        if (!await db.GalleryCategories.AnyAsync(ct))
        {
            db.GalleryCategories.AddRange(
                new GalleryCategory { Name = "Exteriors", Slug = "exteriors", DisplayOrder = 1 },
                new GalleryCategory { Name = "Interiors", Slug = "interiors", DisplayOrder = 2 },
                new GalleryCategory { Name = "Site Progress", Slug = "site-progress", DisplayOrder = 3 },
                new GalleryCategory { Name = "Details & Finishes", Slug = "details-finishes", DisplayOrder = 4 });
        }

        if (!await db.Faqs.AnyAsync(ct)) db.Faqs.AddRange(StarterFaqs());

        await db.SaveChangesAsync(ct);

        if (config.GetValue<bool>("Seed:SampleProjects") && !await db.Projects.IgnoreQueryFilters().AnyAsync(ct))
        {
            var cats = await db.ProjectCategories.ToDictionaryAsync(c => c.Slug, c => c.Id, ct);
            db.Projects.AddRange(SampleProjects(cats));
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded sample projects (flagged IsSample). Remove or replace them before launch.");
        }
    }

    private async Task SeedAdminAsync(CancellationToken ct)
    {
        if (await db.AdminUsers.AnyAsync(ct)) return;
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No admin user exists. Set Seed:AdminEmail and Seed:AdminPassword to create the first administrator.");
            return;
        }
        var user = new AdminUser
        {
            Email = email.Trim().ToLowerInvariant(),
            FullName = config["Seed:AdminName"] ?? "Administrator",
            Role = AdminRole.Admin
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.AdminUsers.Add(user);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Created initial administrator {Email}. Change the password after first login.", user.Email);
    }

    private static IEnumerable<Service> StarterServices() =>
    [
        new()
        {
            Title = "Residential Construction", Slug = "residential-construction", Icon = "home", DisplayOrder = 1, IsFeatured = true,
            ShortDescription = "New homes, villas, independent houses and custom homes — planned around the way you live.",
            Overview = "A home is a long-term investment. We work with you from the first plan through to handover, coordinating the work carefully and keeping you informed at every stage.",
            Scope = "New independent houses\nVillas and custom homes\nFoundation, structure and masonry\nFinishing works coordination",
            Process = "Initial discussion & site visit\nScope, drawings and estimate review\nConstruction with stage-wise updates\nFinishing, inspection and handover",
            SuitableFor = "Homeowners building on their own plot\nFamilies planning a new villa\nLandowners developing a residence",
            MetaTitle = "Residential Construction in Dungarpur | Laksh Suthar",
            MetaDescription = "New homes, villas and independent houses in Dungarpur, Rajasthan, built with careful planning and clear communication."
        },
        new()
        {
            Title = "Commercial Construction", Slug = "commercial-construction", Icon = "building", DisplayOrder = 2, IsFeatured = true,
            ShortDescription = "Shops, offices, showrooms and commercial spaces built for function and durability.",
            Overview = "Commercial spaces need to work hard. We plan layouts, structure and finishes with your business needs, timelines and budget in mind.",
            Scope = "Shops and showrooms\nOffice spaces\nCommercial buildings\nShell and finishing works",
            Process = "Requirement discussion\nSite assessment and planning\nExecution with progress reporting\nFinal checks and handover",
            SuitableFor = "Business owners\nProperty investors\nLandowners developing commercial property",
            MetaTitle = "Commercial Construction in Dungarpur | Laksh Suthar",
            MetaDescription = "Shops, offices and showrooms in Dungarpur, Rajasthan, planned for function, durability and budget."
        },
        new()
        {
            Title = "Turnkey Construction", Slug = "turnkey-construction", Icon = "key", DisplayOrder = 3, IsFeatured = true,
            ShortDescription = "End-to-end project delivery with a single point of responsibility — scope agreed with you up front.",
            Overview = "With turnkey construction, one team coordinates the work from start to finish. The exact scope is agreed with you before the project begins.",
            Scope = "Project planning and coordination\nCivil and structural work\nFinishing coordination\nHandover",
            Process = "Define the scope together\nAgree estimate and milestones\nCoordinated execution\nHandover of the finished space",
            SuitableFor = "Clients who prefer a single point of contact\nOut-of-town plot owners\nBusy professionals",
            MetaTitle = "Turnkey Construction in Dungarpur | Laksh Suthar",
            MetaDescription = "End-to-end construction with one point of responsibility in Dungarpur, Rajasthan."
        },
        new()
        {
            Title = "Renovation & Remodelling", Slug = "renovation-remodelling", Icon = "renovate", DisplayOrder = 4, IsFeatured = true,
            ShortDescription = "Home upgrades, extensions, repairs and interior or exterior improvements.",
            Overview = "Renovation brings new life to an existing space. We assess the current structure, plan the changes carefully and minimise disruption while work is underway.",
            Scope = "Room and floor extensions\nRepairs and upgrades\nInterior improvements\nExterior and facade improvements",
            Process = "Site inspection\nImprovement plan and estimate\nPhased execution\nClean-up and handover",
            SuitableFor = "Older homes needing an upgrade\nFamilies adding space\nShops refreshing their frontage",
            MetaTitle = "Renovation & Remodelling in Dungarpur | Laksh Suthar",
            MetaDescription = "Home upgrades, extensions and repairs in Dungarpur, Rajasthan."
        },
        new()
        {
            Title = "Structural & Civil Works", Slug = "structural-civil-works", Icon = "structure", DisplayOrder = 5, IsPublished = false,
            ShortDescription = "[Draft — publish only if offered] Foundations, RCC structure, masonry and civil works.",
            Overview = "[Owner to confirm scope before publishing.]"
        },
        new()
        {
            Title = "Finishing, Flooring & Waterproofing", Slug = "finishing-flooring-waterproofing", Icon = "finish", DisplayOrder = 6, IsPublished = false,
            ShortDescription = "[Draft — publish only if offered] Flooring, painting, waterproofing and finishing works.",
            Overview = "[Owner to confirm scope before publishing.]"
        }
    ];

    private static IEnumerable<Faq> StarterFaqs() =>
    [
        new() { Category = "Getting started", DisplayOrder = 1, Question = "How do I start a project discussion?",
            Answer = "Fill in the enquiry form on the Contact page with a few details about your project. We will get in touch to understand your requirements and next steps." },
        new() { Category = "Getting started", DisplayOrder = 2, Question = "What information should I share in my enquiry?",
            Answer = "The type of project, its location, the approximate plot or built-up area if known, and a short description of what you have in mind. A budget range is optional but helps us plan the conversation." },
        new() { Category = "Estimates", DisplayOrder = 3, IsPublished = false, Question = "How are estimates prepared?",
            Answer = "[Owner to confirm] Describe how estimates are prepared and whether a site visit is needed first." },
        new() { Category = "Site visits", DisplayOrder = 4, IsPublished = false, Question = "Do you visit the site before giving an estimate?",
            Answer = "[Owner to confirm the site-visit policy.]" },
        new() { Category = "Timelines", DisplayOrder = 5, IsPublished = false, Question = "How long does a typical project take?",
            Answer = "[Owner to confirm] Timelines depend on the size, design and scope of the project." },
        new() { Category = "Materials", DisplayOrder = 6, IsPublished = false, Question = "Who chooses the materials?",
            Answer = "[Owner to confirm the material selection process.]" },
        new() { Category = "Payments", DisplayOrder = 7, IsPublished = false, Question = "How are payments structured?",
            Answer = "[Owner to confirm the payment milestone policy.]" },
        new() { Category = "Service areas", DisplayOrder = 8, IsPublished = false, Question = "Which areas do you serve?",
            Answer = "[Owner to confirm service areas around Dungarpur.]" },
        new() { Category = "Handover", DisplayOrder = 9, IsPublished = false, Question = "What happens at project handover?",
            Answer = "[Owner to confirm the handover process.]" }
    ];

    private static IEnumerable<Project> SampleProjects(Dictionary<string, int> cats) =>
    [
        new()
        {
            Title = "Sample Project — Contemporary Family Residence", Slug = "sample-contemporary-family-residence",
            CategoryId = cats["residential"], Location = "Dungarpur (sample)", IsSample = true, IsPublished = true, IsFeatured = true,
            Status = ProjectStatus.Ongoing,
            Summary = "Placeholder project to demonstrate the portfolio layout. Replace with a real project before launch.",
            Description = "This is sample content created so the website layout can be reviewed. It does not describe a real project. Edit or delete it from the admin panel and upload genuine project photographs.",
            Scope = "Sample scope item — structure\nSample scope item — masonry\nSample scope item — finishing"
        },
        new()
        {
            Title = "Sample Project — Retail Showroom Fit-out", Slug = "sample-retail-showroom",
            CategoryId = cats["commercial"], Location = "Dungarpur (sample)", IsSample = true, IsPublished = true, IsFeatured = true,
            Status = ProjectStatus.Ongoing,
            Summary = "Placeholder project to demonstrate the portfolio layout. Replace with a real project before launch.",
            Description = "Sample content only. Replace with a verified project, its real scope and permitted photographs.",
            Scope = "Sample scope item — shell works\nSample scope item — frontage"
        },
        new()
        {
            Title = "Sample Project — Heritage Home Renovation", Slug = "sample-heritage-home-renovation",
            CategoryId = cats["renovation"], Location = "Dungarpur (sample)", IsSample = true, IsPublished = true, IsFeatured = true,
            Status = ProjectStatus.Ongoing,
            Summary = "Placeholder project to demonstrate the portfolio layout. Replace with a real project before launch.",
            Description = "Sample content only. Replace with a verified project, its real scope and permitted photographs.",
            Scope = "Sample scope item — repairs\nSample scope item — extension"
        }
    ];
}
