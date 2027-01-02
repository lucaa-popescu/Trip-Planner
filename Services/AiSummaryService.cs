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

            var prompt = BuildPrompt(tripTitle, destination, startDate, endDate, activities);

            var payload = new
            {
                model = _options.Model,
                messages = new[]
                {
                    new { role = "system", content = "You are a helpful assistant that summarizes trip itineraries." },
                    new { role = "user", content = prompt }
                },
                temperature = 0.4
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            try
            {
                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return new AiSummaryResult(Success: false, Summary: null, ErrorMessage: $"API request failed with status code {response.StatusCode}: {json}");

                using var document = JsonDocument.Parse(json);
                var content = document.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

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

            return "Ai service request failed";
        }
    }
}
