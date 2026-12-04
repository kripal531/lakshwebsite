using Laksh.Application.Common;
using Laksh.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace Laksh.Infrastructure.Services;

public class StorageOptions
{
    public const string Section = "Storage";
    /// <summary>Physical folder where uploads are stored. Relative paths resolve from the content root.</summary>
    public string RootPath { get; set; } = "wwwroot/uploads";
    /// <summary>Public URL prefix that maps to RootPath.</summary>
    public string PublicBasePath { get; set; } = "/uploads";
    public long MaxFileBytes { get; set; } = 10 * 1024 * 1024;
    public int MaxImageDimension { get; set; } = 2200;
    public int ThumbnailWidth { get; set; } = 640;
    public int Quality { get; set; } = 82;
}

/// <summary>
/// Stores images on local disk. Every upload is validated by extension, size and file signature,
/// fully decoded, auto-oriented, resized, and re-encoded to WebP (which strips EXIF/GPS metadata and any
/// embedded payload). Files get random names, so user-supplied names never reach the file system.
/// Swap this class for a cloud provider by implementing <see cref="IFileStorageService"/>.
/// </summary>
public class LocalFileStorageService(IOptions<StorageOptions> options, string contentRoot, ILogger<LocalFileStorageService> logger)
    : IFileStorageService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private readonly StorageOptions _o = options.Value;
    private string Root => Path.GetFullPath(Path.IsPathRooted(_o.RootPath) ? _o.RootPath : Path.Combine(contentRoot, _o.RootPath));

    public async Task<StoredImage> SaveImageAsync(Stream content, string originalFileName, long length, string folder, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            throw new BusinessRuleException($"'{originalFileName}': only JPG, PNG and WebP images are allowed.");
        if (length <= 0) throw new BusinessRuleException($"'{originalFileName}' is empty.");
        if (length > _o.MaxFileBytes)
            throw new BusinessRuleException($"'{originalFileName}' is larger than {_o.MaxFileBytes / 1024 / 1024} MB.");

        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        if (!HasImageSignature(bytes))
            throw new BusinessRuleException($"'{originalFileName}' is not a valid image file.");

        using var bitmap = DecodeOriented(bytes)
            ?? throw new BusinessRuleException($"'{originalFileName}' could not be read as an image.");

        var safeFolder = string.Join('/', folder.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(SlugHelper.Generate));
        var dir = Path.Combine(Root, safeFolder);
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N");

        await WriteWebp(bitmap, _o.MaxImageDimension, Path.Combine(dir, name + ".webp"), ct);
        await WriteWebp(bitmap, _o.ThumbnailWidth, Path.Combine(dir, name + "_thumb.webp"), ct);

        var baseUrl = $"{_o.PublicBasePath.TrimEnd('/')}/{safeFolder}";
        logger.LogInformation("Stored image {File} in {Folder}", name, safeFolder);
        return new StoredImage($"{baseUrl}/{name}.webp", $"{baseUrl}/{name}_thumb.webp");
    }

    public Task DeleteAsync(string? url, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(_o.PublicBasePath, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;
        var relative = url[_o.PublicBasePath.Length..].TrimStart('/');
        var full = Path.GetFullPath(Path.Combine(Root, relative));
        // Path traversal guard: only delete inside the storage root.
        if (full.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(full))
        {
            try { File.Delete(full); }
            catch (IOException ex) { logger.LogWarning(ex, "Could not delete {File}", full); }
        }
        return Task.CompletedTask;
    }

    private static bool HasImageSignature(byte[] b) =>
        b.Length > 12 && (
            (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) ||                                    // JPEG
            (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) ||                    // PNG
            (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P')); // WebP

    private static SKBitmap? DecodeOriented(byte[] bytes)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec is null) return null;
        if (codec.Info.Width * (long)codec.Info.Height > 60_000_000) throw new BusinessRuleException("Image dimensions are too large.");
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bmp = new SKBitmap(info);
        var result = codec.GetPixels(info, bmp.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) { bmp.Dispose(); return null; }
        return ApplyOrigin(bmp, codec.EncodedOrigin);
    }

    private static SKBitmap ApplyOrigin(SKBitmap src, SKEncodedOrigin origin)
    {
        if (origin == SKEncodedOrigin.TopLeft) return src;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var dst = new SKBitmap(swap ? src.Height : src.Width, swap ? src.Width : src.Height, src.ColorType, src.AlphaType);
        float w = src.Width, h = src.Height;
        // x' = a*x + b*y + c ; y' = d*x + e*y + f  (EXIF orientation 2..8)
        var m = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity
        };
        using (var c = new SKCanvas(dst))
        {
            c.SetMatrix(m);
            c.DrawBitmap(src, 0, 0);
        }
        src.Dispose();
        return dst;
    }

    private async Task WriteWebp(SKBitmap source, int maxDim, string path, CancellationToken ct)
    {
        var scale = Math.Min(1.0, maxDim / (double)Math.Max(source.Width, source.Height));
        var w = Math.Max(1, (int)Math.Round(source.Width * scale));
        var h = Math.Max(1, (int)Math.Round(source.Height * scale));
        using var resized = scale < 1.0
            ? source.Resize(new SKImageInfo(w, h, source.ColorType, source.AlphaType), new SKSamplingOptions(SKCubicResampler.Mitchell))
            : source.Copy();
        using var image = SKImage.FromBitmap(resized);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, _o.Quality);
        await using var fs = File.Create(path);
        encoded.SaveTo(fs);
        await fs.FlushAsync(ct);
    }
}
