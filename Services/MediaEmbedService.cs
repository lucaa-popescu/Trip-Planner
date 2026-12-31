using System.Text.RegularExpressions;

namespace TripPlanner.Services
{
    public class MediaEmbedService : IMediaEmbedService
    {
        private static readonly HashSet<string> YouTubeHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "youtube.com",
            "www.youtube.com",
            "m.youtube.com",
            "youtu.be",
            "www.youtube-nocookie.com",
            "youtube-nocookie.com"
        };

        private static readonly HashSet<string> VimeoHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "vimeo.com",
            "www.vimeo.com",
            "player.vimeo.com"
        };

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mov", ".webm"
        };

        private static readonly Regex YouTubeIdRegex = new(@"^[A-Za-z0-9_-]{6,20}$", RegexOptions.Compiled);
        private static readonly Regex VimeoIdRegex = new(@"^\d{5,15}$", RegexOptions.Compiled);

        public bool TryNormalizeEmbedUrl(string? rawUrl, out string? embedUrl, out string? errorMessage)
        {
            embedUrl = null;
            errorMessage = null;

            if (string.IsNullOrWhiteSpace(rawUrl))
            {
                return true;
            }

            if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var uri))
            {
                errorMessage = "Linkul de embed nu este un URL valid.";
                return false;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Linkul de embed trebuie sa foloseasca HTTPS.";
                return false;
            }

            var host = uri.Host;
            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (YouTubeHosts.Contains(host))
            {
                var videoId = ExtractYouTubeId(host, segments, uri.Query);
                if (string.IsNullOrWhiteSpace(videoId) || !YouTubeIdRegex.IsMatch(videoId))
                {
                    errorMessage = "Linkul YouTube nu contine un ID de videoclip valid.";
                    return false;
                }

                embedUrl = $"https://www.youtube-nocookie.com/embed/{videoId}";
                return true;
            }

            if (VimeoHosts.Contains(host))
            {
                var videoId = ExtractVimeoId(host, segments);
                if (string.IsNullOrWhiteSpace(videoId) || !VimeoIdRegex.IsMatch(videoId))
                {
                    errorMessage = "Linkul Vimeo nu contine un ID de videoclip valid.";
                    return false;
                }

                embedUrl = $"https://player.vimeo.com/video/{videoId}";
                return true;
            }

            errorMessage = "Sunt permise doar linkuri embed de pe YouTube sau Vimeo.";
            return false;
        }

        public bool IsImagePath(string? mediaPath)
        {
            var ext = GetExtension(mediaPath);
            return ext is not null && ImageExtensions.Contains(ext);
        }

        public bool IsVideoPath(string? mediaPath)
        {
            var ext = GetExtension(mediaPath);
            return ext is not null && VideoExtensions.Contains(ext);
        }

        private static string? ExtractYouTubeId(string host, string[] segments, string query)
        {
            if (host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
            {
                return segments.Length >= 1 ? segments[0] : null;
            }

            if (segments.Length >= 2 && (segments[0] is "embed" or "shorts" or "live" or "v"))
            {
                return segments[1];
            }

            var vParam = ParseQueryParam(query, "v");
            return string.IsNullOrWhiteSpace(vParam) ? null : vParam;
        }

        private static string? ExtractVimeoId(string host, string[] segments)
        {
            if (host.Equals("player.vimeo.com", StringComparison.OrdinalIgnoreCase))
            {
                if (segments.Length >= 3 && segments[0] == "video")
                {
                    return segments[2];
                }
                if (segments.Length >= 2 && segments[0] == "video")
                {
                    return segments[1];
                }
                return null;
            }

            return segments.Length >= 1 ? segments[^1] : null;
        }

        private static string? ParseQueryParam(string query, string key)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return null;
            }

            foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = part.IndexOf('=');
                if (idx <= 0)
                {
                    continue;
                }

                var name = Uri.UnescapeDataString(part[..idx]);
                if (name.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(part[(idx + 1)..]);
                }
            }

            return null;
        }

        private static string? GetExtension(string? mediaPath)
        {
            if (string.IsNullOrWhiteSpace(mediaPath))
            {
                return null;
            }

            var cleanPath = mediaPath.Split('?', '#')[0];
            var ext = Path.GetExtension(cleanPath);
            return string.IsNullOrWhiteSpace(ext) ? null : ext.ToLowerInvariant();
        }
    }
}