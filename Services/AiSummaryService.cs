using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace TripPlanner.Services
{
    public sealed class AiSummaryService : IAiSummaryService
    {
        private readonly HttpClient _httpClient;
        private readonly AiSummaryOptions _options;

        public AiSummaryService(HttpClient httpClient, IOptions<AiSummaryOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<AiSummaryResult> GenerateTripSummaryAsync(
            string tripTitle,
            string destination,
            DateTime? startDate,
            DateTime? endDate,
            IEnumerable<TripActivityPromptItem> activities,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                return new AiSummaryResult(
                    Success: false, 
                    Summary: null,
                    ErrorMessage: "API key is not configured.");
            }

            var endpoint = BuildEndpoint(_options.Endpoint, _options.Model);
            var prompt = BuildPrompt(tripTitle, destination, startDate, endDate, activities);

            var payload = new
            {
                system_instruction = new
                {
                    parts = new[]
                    {
                        new { text = "You are a helpful assistant that summarizes trip itineraries." }
                    }
                },
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.4
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("x-goog-api-key", _options.ApiKey.Trim());
            request.Content = JsonContent.Create(payload);

            try
            {
                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var detail = ExtractErrorMessage(json);
                    return new AiSummaryResult(
                        Success: false,
                        Summary: null,
                        ErrorMessage: $"API request failed with status code {response.StatusCode}: {detail}");
                }

                using var document = JsonDocument.Parse(json);
                var content = ExtractCandidateText(document.RootElement);

                return new AiSummaryResult(
                    Success: !string.IsNullOrWhiteSpace(content),
                    Summary: content?.Trim(),
                    ErrorMessage: string.IsNullOrWhiteSpace(content) ? "AI returned an empty summary." : null);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return new AiSummaryResult(Success: false, Summary: null, ErrorMessage: "The request timed out.", IsTimeout: true);
            }
            catch (HttpRequestException ex)
            {
                return new AiSummaryResult(Success: false, Summary: null, ErrorMessage: $"An error occurred: {ex.Message}");
            }
            catch (JsonException)
            {
                return new AiSummaryResult(Success: false, Summary: null, ErrorMessage: "Failed to parse the API response.");
            }
        }

        private static string BuildEndpoint(string? endpoint, string? model)
        {
            var resolvedModel = string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash" : model.Trim();
            var raw = string.IsNullOrWhiteSpace(endpoint)
                ? "https://generativelanguage.googleapis.com/v1beta/models"
                : endpoint.Trim().TrimEnd('/');

            if (raw.EndsWith(":generateContent", StringComparison.OrdinalIgnoreCase))
                return raw;

            if (raw.EndsWith($"/models/{resolvedModel}", StringComparison.OrdinalIgnoreCase))
                return $"{raw}:generateContent";

            return $"{raw}/{resolvedModel}:generateContent";
        }

        private static string? ExtractCandidateText(JsonElement root)
        {
            if (!root.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return null;
            }

            var first = candidates[0];
            if (!first.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var textProp) && textProp.ValueKind == JsonValueKind.String)
                {
                    sb.AppendLine(textProp.GetString());
                }
            }

            return sb.ToString();
        }

        private static string BuildPrompt(
            string tripTitle,
            string destination,
            DateTime? startDate,
            DateTime? endDate,
            IEnumerable<TripActivityPromptItem> activities)
        {
            var ordered = activities
                .OrderBy(a => a.DataInceput ?? a.DataReferinta ?? DateTime.MaxValue)
                .ThenBy(a => a.Titlu)
                .GroupBy(a => (a.DataInceput ?? a.DataReferinta)?.Date);

            var sb = new StringBuilder();
            sb.AppendLine("Please summarize the following trip itinerary");
            sb.AppendLine($"Trip: {tripTitle} | Destination: {destination}");
            sb.AppendLine($"Length of stay: {startDate?.ToString("dd.MM.yyyy") ?? "-"} - {endDate?.ToString("dd.MM.yyyy") ?? "-"}");
            sb.AppendLine("Activities:");

            foreach (var dayGroup in ordered)
            {
                var dayLabel = dayGroup.Key.HasValue
                    ? dayGroup.Key.Value.ToString("dddd, dd MMM yyyy")
                    : "No specific date";
                sb.AppendLine($"- {dayLabel}:");

                foreach (var act in dayGroup)
                {
                    var interval = act.DataInceput.HasValue && act.DataSfarsit.HasValue
                        ? $"{act.DataInceput:HH:mm} - {act.DataSfarsit:HH:mm}"
                        : act.DataInceput?.ToString("HH:mm") ?? "No specific time";

                    sb.AppendLine($" * [{act.Status}] ({interval}) {act.Titlu}");
                }
            }

            return sb.ToString();
        }

        private static string ExtractErrorMessage(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.TryGetProperty("error", out var error) && error.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? "Unknown error.";
                }
            }
            catch
            {
            }

            return string.IsNullOrWhiteSpace(json) ? "Ai service request failed" : json;
        }
    }
}
