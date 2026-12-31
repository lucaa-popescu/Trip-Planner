namespace TripPlanner.Services
{
    public interface IMediaEmbedService
    {
        bool TryNormalizeEmbedUrl(string? rawUrl, out string? embedUrl, out string? errorMessage);

        bool IsImagePath(string? mediaPath);

        bool IsVideoPath(string? mediaPath);
    }
}