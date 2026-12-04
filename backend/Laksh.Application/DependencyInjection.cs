using FluentValidation;
using Laksh.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laksh.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<AuthService>();
        services.AddScoped<AdminUserService>();
        services.AddScoped<ServiceCatalogService>();
        services.AddScoped<ProjectCategoryService>();
        services.AddScoped<ProjectService>();
        services.AddScoped<GalleryService>();
        services.AddScoped<FaqService>();
        services.AddScoped<TestimonialService>();
        services.AddScoped<SiteSettingsService>();
        services.AddScoped<EnquiryService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<SitemapService>();
        return services;
    }
}
