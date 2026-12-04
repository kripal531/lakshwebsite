using System.IdentityModel.Tokens.Jwt;
using FluentValidation;
using Laksh.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Laksh.WebApi.Infrastructure;

public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private System.Security.Claims.ClaimsPrincipal? User => accessor.HttpContext?.User;
    public int? UserId => int.TryParse(User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : null;
    public string? Email => User?.FindFirst(JwtRegisteredClaimNames.Email)?.Value;
    public bool IsAdmin => User?.IsInRole("Admin") ?? false;
}

/// <summary>Runs FluentValidation validators for every action argument that has one.</summary>
public class ValidationFilter(IServiceProvider services) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null) continue;
            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            if (services.GetService(validatorType) is not IValidator validator) continue;
            var result = await validator.ValidateAsync(new ValidationContext<object>(arg), context.HttpContext.RequestAborted);
            if (!result.IsValid)
            {
                var errors = result.Errors
                    .GroupBy(e => JsonName(e.PropertyName))
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
                context.Result = new BadRequestObjectResult(ApiResponse<object>.Fail("Please correct the highlighted fields.", errors));
                return;
            }
        }
        await next();
    }

    private static string JsonName(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}

/// <summary>Centralised exception → consistent JSON envelope mapping.</summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, message) = ex switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
            ConflictException => (StatusCodes.Status409Conflict, ex.Message),
            BusinessRuleException => (StatusCodes.Status400BadRequest, ex.Message),
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, ex.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, ex.Message),
            BadHttpRequestException b => (b.StatusCode, "The request was invalid or too large."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "A record with the same unique value already exists."),
            OperationCanceledException => (499, "Request cancelled."),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong on our side. Please try again.")
        };

        if (status >= 500) logger.LogError(ex, "Unhandled exception for {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
        else logger.LogInformation("Request failed with {Status}: {Message}", status, ex.Message);

        var payload = ApiResponse<object>.Fail(message);
        if (status >= 500 && env.IsDevelopment())
            payload = ApiResponse<object>.Fail(message, new Dictionary<string, string[]> { ["detail"] = [ex.Message] });

        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(payload, ct);
        return true;
    }
}

public static class SecurityHeaders
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        var path = ctx.Request.Path;
        if (path.StartsWithSegments("/api") || path.StartsWithSegments("/uploads"))
            h["Content-Security-Policy"] = "default-src 'none'; img-src 'self'; frame-ancestors 'none'";
        else if (!path.StartsWithSegments("/swagger"))
            // Website pages (when the React build is hosted by this app).
            h["Content-Security-Policy"] =
                "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:; " +
                "font-src 'self' data:; connect-src 'self'; frame-src https://www.google.com; " +
                "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        await next();
    });
}
