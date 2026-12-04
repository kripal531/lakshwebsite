using Laksh.Application.Interfaces;
using Laksh.Domain.Entities;
using Laksh.Infrastructure.Persistence;
using Laksh.Infrastructure.Repositories;
using Laksh.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Laksh.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config, string contentRoot)
    {
        var cs = config.GetConnectionString("DefaultConnection")
                 ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<LakshDbContext>(o => o.UseNpgsql(cs, npg =>
        {
            npg.MigrationsAssembly(typeof(LakshDbContext).Assembly.FullName);
            npg.EnableRetryOnFailure(3);
        }));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LakshDbContext>());

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IGalleryRepository, GalleryRepository>();
        services.AddScoped<IEnquiryRepository, EnquiryRepository>();

        services.Configure<StorageOptions>(config.GetSection(StorageOptions.Section));
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));
        services.AddScoped<IFileStorageService>(sp => new LocalFileStorageService(
            sp.GetRequiredService<IOptions<StorageOptions>>(), contentRoot,
            sp.GetRequiredService<ILogger<LocalFileStorageService>>()));
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
        services.AddScoped<DbSeeder>();
        return services;
    }
}
