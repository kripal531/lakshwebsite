using Laksh.Application.Common;
using Laksh.Application.Interfaces;
using Laksh.Domain.Common;
using Laksh.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Laksh.Infrastructure.Persistence;

public class LakshDbContext(DbContextOptions<LakshDbContext> options, ICurrentUserService? currentUser = null)
    : DbContext(options), IUnitOfWork
{
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ProjectCategory> ProjectCategories => Set<ProjectCategory>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectImage> ProjectImages => Set<ProjectImage>();
    public DbSet<GalleryCategory> GalleryCategories => Set<GalleryCategory>();
    public DbSet<GalleryImage> GalleryImages => Set<GalleryImage>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<EnquiryNote> EnquiryNotes => Set<EnquiryNote>();
    public DbSet<Testimonial> Testimonials => Set<Testimonial>();
    public DbSet<Faq> Faqs => Set<Faq>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AdminUser>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Service>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.ShortDescription).HasMaxLength(400).IsRequired();
            e.Property(x => x.ImageUrl).HasMaxLength(500);
            e.Property(x => x.Icon).HasMaxLength(50);
            Seo(e);
            e.HasIndex(x => new { x.IsPublished, x.DisplayOrder });
        });

        b.Entity<ProjectCategory>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        b.Entity<Project>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(220).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Location).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(500).IsRequired();
            e.Property(x => x.Area).HasMaxLength(100);
            e.Property(x => x.CoverImageUrl).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            Seo(e);
            e.HasOne(x => x.Category).WithMany(c => c.Projects).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.IsPublished, x.IsFeatured });
            e.HasIndex(x => x.Status);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<ProjectImage>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            e.Property(x => x.ThumbnailUrl).HasMaxLength(500);
            e.Property(x => x.AltText).HasMaxLength(250).IsRequired();
            e.Property(x => x.Caption).HasMaxLength(300);
            e.HasOne(x => x.Project).WithMany(p => p.Images).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ProjectId, x.DisplayOrder });
            e.HasQueryFilter(x => !x.Project!.IsDeleted);
        });

        b.Entity<GalleryCategory>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        b.Entity<GalleryImage>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            e.Property(x => x.ThumbnailUrl).HasMaxLength(500);
            e.Property(x => x.AltText).HasMaxLength(250).IsRequired();
            e.Property(x => x.Caption).HasMaxLength(300);
            e.HasOne(x => x.Category).WithMany(c => c.Images).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.IsPublished, x.DisplayOrder });
        });

        b.Entity<Enquiry>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.ProjectType).HasMaxLength(100).IsRequired();
            e.Property(x => x.ProjectLocation).HasMaxLength(200).IsRequired();
            e.Property(x => x.ApproxArea).HasMaxLength(100);
            e.Property(x => x.BudgetRange).HasMaxLength(100);
            e.Property(x => x.PreferredContactTime).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.CreatedAt);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<EnquiryNote>(e =>
        {
            e.Property(x => x.Note).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.Enquiry).WithMany(q => q.Notes).HasForeignKey(x => x.EnquiryId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.Enquiry!.IsDeleted);
        });

        b.Entity<Testimonial>(e =>
        {
            e.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Quote).HasMaxLength(1500).IsRequired();
            e.Property(x => x.Designation).HasMaxLength(150);
            e.Property(x => x.ProjectReference).HasMaxLength(200);
            e.ToTable(t => t.HasCheckConstraint("CK_Testimonials_Rating", "\"Rating\" IS NULL OR (\"Rating\" BETWEEN 1 AND 5)"));
            e.ToTable(t => t.HasCheckConstraint("CK_Testimonials_ConsentBeforePublish", "NOT \"IsPublished\" OR \"ConsentConfirmed\""));
        });

        b.Entity<Faq>(e =>
        {
            e.Property(x => x.Question).HasMaxLength(300).IsRequired();
            e.Property(x => x.Answer).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Category).HasMaxLength(100);
            e.HasOne(x => x.Service).WithMany(s => s.Faqs).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<SiteSetting>(e =>
        {
            e.Property(x => x.BusinessName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.WhatsAppNumber).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.DefaultMetaTitle).HasMaxLength(70);
            e.Property(x => x.DefaultMetaDescription).HasMaxLength(170);
        });

        foreach (var entity in b.Model.GetEntityTypes())
        {
            foreach (var p in entity.GetProperties().Where(p => p.Name is "CreatedBy" or "UpdatedBy"))
                p.SetMaxLength(200);
        }
    }

    private static void Seo<T>(EntityTypeBuilder<T> e) where T : class, ISeoEntity
    {
        e.Property(x => x.MetaTitle).HasMaxLength(70);
        e.Property(x => x.MetaDescription).HasMaxLength(170);
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var who = currentUser?.Email;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
                entry.Entity.CreatedBy ??= who;
                entry.Entity.UpdatedBy = who;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedBy = who;
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Property(x => x.CreatedBy).IsModified = false;
            }
        }
        return base.SaveChangesAsync(ct);
    }
}
