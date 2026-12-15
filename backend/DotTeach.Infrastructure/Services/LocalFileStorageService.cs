using DotTeach.Application.Interfaces;

namespace DotTeach.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _webRoot;

    public LocalFileStorageService(string webRootPath)
    {
        _webRoot = Path.GetFullPath(webRootPath);
    }

    public async Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken ct = default)
    {
        var dir = Path.Combine(_webRoot, "uploads", folder);
        Directory.CreateDirectory(dir);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(dir, fileName);

        await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fs, ct);

        return $"/uploads/{folder}/{fileName}";
    }

    public Task DeleteAsync(string relativeUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl) || !relativeUrl.StartsWith("/uploads/", StringComparison.Ordinal))
            return Task.CompletedTask;

        var uploadsRoot = Path.GetFullPath(Path.Combine(_webRoot, "uploads")) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(Path.Combine(_webRoot, relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

        if (target.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(target))
            File.Delete(target);

        return Task.CompletedTask;
    }
}