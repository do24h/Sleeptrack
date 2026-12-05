namespace Sleeptrack_SaaS.Services;

public sealed class EquipmentPhotos(IWebHostEnvironment environment, IConfiguration configuration,
    ILogger<EquipmentPhotos> logger)
{
    private const int MaxBytes = 5 * 1024 * 1024;
    private const string UrlPrefix = "/equipment/photos/";
    private readonly string _directory = Path.GetFullPath(
        configuration["EquipmentPhotos:Directory"] ?? ".equipment-photos", environment.ContentRootPath);

    public async Task<string?> SaveAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length is < 12 or > MaxBytes)
            return null;

        await using var input = file.OpenReadStream();
        var header = new byte[12];
        await input.ReadExactlyAsync(header, ct);
        var extension = DetectExtension(header);
        if (extension is null)
            return null;

        Directory.CreateDirectory(_directory);
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(_directory, name);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await output.WriteAsync(header, ct);
            await input.CopyToAsync(output, ct);
        }
        catch
        {
            TryDelete(UrlPrefix + name);
            throw;
        }

        return UrlPrefix + name;
    }

    public (string Path, string ContentType)? Find(string name)
    {
        var path = GetPath(name);
        if (path is null || !File.Exists(path))
            return null;

        var contentType = Path.GetExtension(name) switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            _ => "image/webp"
        };
        return (path, contentType);
    }

    public void TryDelete(string? url)
    {
        if (url is null || !url.StartsWith(UrlPrefix, StringComparison.Ordinal) ||
            GetPath(url[UrlPrefix.Length..]) is not { } path)
            return;

        try
        {
            File.Delete(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "Impossible de supprimer une photo d’équipement.");
        }
    }

    private string? GetPath(string name)
    {
        var extension = Path.GetExtension(name);
        if (extension is not (".jpg" or ".png" or ".webp") ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _) ||
            name != Path.GetFileName(name))
            return null;

        return Path.Combine(_directory, name);
    }

    private static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
            return ".jpg";
        if (header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        if (header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8))
            return ".webp";

        return null;
    }
}