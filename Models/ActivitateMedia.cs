namespace TripPlanner.Models
{
    public class ActivitateMedia
    {
        public int Id { get; set; }

        public int ActivitateId { get; set; }
        public Activitate? Activitate { get; set; }

        public string? MediaPath { get; set; }
        public string? MediaEmbedUrl { get; set; }

        public DateTime DataAdaugarii { get; set; } = DateTime.UtcNow;
    }
}