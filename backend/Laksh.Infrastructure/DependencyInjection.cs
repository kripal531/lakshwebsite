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
        var cs = config.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(cs))
            throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        cs = NormalizeConnectionString(cs);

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

    /// <summary>
    /// Accepts either an Npgsql key/value string or a URL such as
    /// postgresql://user:pass@host:5432/db (the format Render and Heroku provide).
    /// </summary>
    public static string NormalizeConnectionString(string cs)
    {
        if (!cs.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !cs.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return cs;

        var uri = new Uri(cs);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        };
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) && kv.Length == 2 &&
                Enum.TryParse<Npgsql.SslMode>(kv[1], true, out var mode))
                builder.SslMode = mode;
        }
        return builder.ConnectionString;
    }
}
