using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Laksh.Application.Common;

/// <summary>Consistent envelope for every API response.</summary>
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public IDictionary<string, string[]>? Errors { get; init; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new() { Success = true, Data = data, Message = message };
    public static ApiResponse<T> Fail(string message, IDictionary<string, string[]>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors };
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) => new()
    {
        Items = Items.Select(map).ToList(),
        Page = Page,
        PageSize = PageSize,
        TotalCount = TotalCount
    };
}

public abstract class PagedQuery
{
    private int _page = 1;
    private int _pageSize = 12;
    public int Page { get => _page; set => _page = value < 1 ? 1 : value; }
    public int PageSize { get => _pageSize; set => _pageSize = value is < 1 or > 100 ? 12 : value; }
    public string? Sort { get; set; }
}

public class NotFoundException(string message) : Exception(message);
public class ConflictException(string message) : Exception(message);
public class ForbiddenException(string message) : Exception(message);
public class AuthenticationFailedException(string message) : Exception(message);
public class BusinessRuleException(string message) : Exception(message);

public static partial class SlugHelper
{
    public static string Generate(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var normalized = input.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        var slug = NonAlphaNum().Replace(sb.ToString(), "-");
        slug = MultiDash().Replace(slug, "-").Trim('-');
        return slug.Length > 120 ? slug[..120].Trim('-') : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")] private static partial Regex NonAlphaNum();
    [GeneratedRegex("-{2,}")] private static partial Regex MultiDash();
}

public interface ICurrentUserService
{
    int? UserId { get; }
    string? Email { get; }
    bool IsAdmin { get; }
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
