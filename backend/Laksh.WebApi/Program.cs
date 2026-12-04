using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Laksh.Application;
using Laksh.Application.Common;
using Laksh.Application.Services;
using Laksh.Infrastructure;
using Laksh.Infrastructure.Persistence;
using Laksh.Infrastructure.Services;
using Laksh.WebApi.Controllers;
using Laksh.WebApi.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Hosting platforms such as Render provide the port to listen on via PORT.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// ---------- Logging (structured) ----------
builder.Logging.ClearProviders();
if (builder.Environment.IsDevelopment()) builder.Logging.AddSimpleConsole(o => { o.SingleLine = true; o.TimestampFormat = "HH:mm:ss "; });
else builder.Logging.AddJsonConsole(o => o.UseUtcTimestamp = true);

// ---------- Layers ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(config, builder.Environment.ContentRootPath);

// ---------- MVC + consistent responses ----------
builder.Services.AddScoped<ValidationFilter>();
builder.Services.AddControllers(o => o.Filters.AddService<ValidationFilter>())
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });
builder.Services.Configure<ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = ctx =>
{
    var errors = ctx.ModelState.Where(kv => kv.Value?.Errors.Count > 0)
        .ToDictionary(kv => kv.Key.TrimStart('$', '.'), kv => kv.Value!.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).ToArray());
    return new BadRequestObjectResult(ApiResponse<object>.Fail("The request contains invalid data.", errors));
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOutputCache();

// ---------- Auth ----------
var jwt = config.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be configured (min 32 chars). Use user-secrets or the Jwt__Key environment variable.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt.Issuer,
        ValidateAudience = true, ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = JwtRegisteredClaimNames.Name, RoleClaimType = ClaimTypes.Role
    };
    o.Events = new JwtBearerEvents
    {
        // Reject tokens issued before a logout / password change / deactivation.
        OnTokenValidated = async ctx =>
        {
            var auth = ctx.HttpContext.RequestServices.GetRequiredService<AuthService>();
            var sub = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var stamp = ctx.Principal?.FindFirst(LakshClaims.SecurityStamp)?.Value;
            if (!int.TryParse(sub, out var id) || !await auth.IsTokenStampValidAsync(id, stamp, ctx.HttpContext.RequestAborted))
                ctx.Fail("Session is no longer valid.");
        },
        OnChallenge = async ctx =>
        {
            ctx.HandleResponse();
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Please sign in to continue."));
        },
        OnForbidden = async ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("You do not have permission to do this."));
        }
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireAuthenticatedUser().RequireRole("Admin", "Editor"))
    .AddPolicy(Policies.AdminOnly, p => p.RequireAuthenticatedUser().RequireRole("Admin"));

// ---------- Rate limiting ----------
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
        await ctx.HttpContext.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Too many requests. Please wait a few minutes and try again."), ct);
    static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    o.AddPolicy("enquiry", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
    o.AddPolicy("login", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
});

// ---------- CORS ----------
var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()
    .WithExposedHeaders("Content-Disposition")));

// ---------- Swagger / OpenAPI ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Laksh Suthar Construction API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Paste the token from POST /api/admin/auth/login"
    });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] });
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Behind a managed load balancer (Render, Azure, etc.) the proxy address is not known in advance.
    if (config.GetValue<bool>("Hosting:TrustAllProxies"))
    {
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    }
});
builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(180));

var app = builder.Build();

// ---------- Database: apply migrations + seed ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LakshDbContext>();
    if (config.GetValue("Database:MigrateOnStartup", true)) await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
}

// ---------- Pipeline ----------
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseSecurityHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    // Platforms that terminate TLS themselves (Render) already force HTTPS; their internal health checks use HTTP.
    if (config.GetValue("Hosting:HttpsRedirection", true)) app.UseHttpsRedirection();
}

var storage = config.GetSection(StorageOptions.Section).Get<StorageOptions>() ?? new StorageOptions();
var uploadRoot = Path.GetFullPath(Path.IsPathRooted(storage.RootPath) ? storage.RootPath : Path.Combine(app.Environment.ContentRootPath, storage.RootPath));
Directory.CreateDirectory(uploadRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadRoot),
    RequestPath = storage.PublicBasePath,
    ServeUnknownFileTypes = false,
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.CacheControl = "public,max-age=2592000,immutable";
        ctx.Context.Response.Headers["Cross-Origin-Resource-Policy"] = "cross-origin";
    }
});

// ---------- Optional: host the built React app (single-service deployment) ----------
// When the frontend build is copied into wwwroot (see Dockerfile) it is served from here.
// Static files must run before routing, otherwise the SPA fallback endpoint would swallow /assets requests.
var hostSpa = File.Exists(Path.Combine(app.Environment.WebRootPath ?? "", "index.html"));
if (hostSpa)
{
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            // Vite emits content-hashed file names under /assets, so they can be cached forever.
            if (ctx.Context.Request.Path.StartsWithSegments("/assets"))
                ctx.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        }
    });
}

if (app.Environment.IsDevelopment() || config.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.DocumentTitle = "Laksh API");
}

app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(ApiResponse<object>.Ok(new { status = "healthy" }))).ExcludeFromDescription();

// SPA fallback: unknown non-API routes return index.html so React Router can handle them.
if (hostSpa)
{
    app.MapFallback("/api/{**rest}", () => Results.NotFound(ApiResponse<object>.Fail("Endpoint not found.")));
    app.MapFallbackToFile("index.html", new StaticFileOptions
    {
        OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
    });
}

app.Run();

public partial class Program;
