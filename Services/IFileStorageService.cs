using Microsoft.AspNetCore.Http;

namespace TripPlanner.Services;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(IFormFile file, CancellationToken cancellationToken = default);

    Task DeleteFileAsync(string? filePath, CancellationToken cancellationToken = default);

    Task<string> ReplaceFileAsync(string? oldFilePath, IFormFile newFile, CancellationToken cancellationToken = default);
}