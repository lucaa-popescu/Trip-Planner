namespace TripPlanner.Services
{
    public sealed class AiSummaryOptions
    {
        public const string SectionName = "AiSummary";
        public string Provider { get; set; } = "OpenAi";
        public string Model { get; set; } = "gpt-4o-mini";
        public string Endpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
        public string? ApiKey { get; set; }
        public int TimeoutSeconds { get; set; } = 20;
    }

    public sealed record TripActivityPromptItem(
        string Titlu,
        string? Descriere,
        DateTime? DataReferinta,
        DateTime? DataInceput,
        DateTime? DataSfarsit,
        string Status);

    public sealed record AiSummaryResult(
        bool Success,
        string? Summary,
        string? ErrorMessage,
        bool IsTimeout = false);

    public interface IAiSummaryService
    {
        Task<AiSummaryResult> GenerateTripSummaryAsync(
            string tripTitle,
            string destination,
            DateTime? startDate,
            DateTime? endDate,
            IEnumerable<TripActivityPromptItem> activities,
            CancellationToken cancellationToken = default);
    }
}
