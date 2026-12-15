using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace TripPlanner.Services;

public class LocalFileStorageService : IFileStorageService
{
    private const long MaxImageBytes = 10 * 1024 * 1024; // 10 MB
    private const long MaxVideoBytes = 50 * 1024 * 1024; // 50 MB

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".webm"
    };

    private readonly IWebHostEnvironment _environment;

    public LocalFileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SaveFileAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            throw new InvalidOperationException("Fișierul selectat este gol sau lipsă.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension))
        {
            throw new InvalidOperationException("Fișierul nu are o extensie validă.");
        }

        long maxBytes;
        if (ImageExtensions.Contains(extension))
        {
            maxBytes = MaxImageBytes;
        }
        else if (VideoExtensions.Contains(extension))
        {
            maxBytes = MaxVideoBytes;
        }
        else
        {
            throw new InvalidOperationException($"Extensia '{extension}' nu este permisă. Sunt acceptate doar imagini și videoclipuri.");
        }

        if (file.Length > maxBytes)
        {
            var maxMb = maxBytes / (1024 * 1024);
            throw new InvalidOperationException($"Fișierul este prea mare. Limita maximă este de {maxMb} MB.");
        }

        var uploadsFolder = GetUploadsFolder();
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(uploadsFolder, uniqueFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream, cancellationToken);

        return $"/uploads/{uniqueFileName}";
    }

    public Task DeleteFileAsync(string? filePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.CompletedTask;
        }

        var uploadsFolder = Path.GetFullPath(GetUploadsFolder());
        var normalizedRelative = filePath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var fileName = Path.GetFileName(normalizedRelative);

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Task.CompletedTask;
        }

        var candidatePath = Path.GetFullPath(Path.Combine(uploadsFolder, fileName));
        var uploadsPrefix = uploadsFolder.EndsWith(Path.DirectorySeparatorChar)
            ? uploadsFolder
            : uploadsFolder + Path.DirectorySeparatorChar;

        if (candidatePath.StartsWith(uploadsPrefix, StringComparison.OrdinalIgnoreCase) && File.Exists(candidatePath))
        {
            File.Delete(candidatePath);
        }

        return Task.CompletedTask;
    }

    public async Task<string> ReplaceFileAsync(string? oldFilePath, IFormFile newFile, CancellationToken cancellationToken = default)
    {
        var savedPath = await SaveFileAsync(newFile, cancellationToken);
        await DeleteFileAsync(oldFilePath, cancellationToken);
        return savedPath;
    }

    private string GetUploadsFolder()
    {
        var webRoot = _environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        return Path.Combine(webRoot, "uploads");
    }
}