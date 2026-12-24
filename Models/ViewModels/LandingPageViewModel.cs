using TripPlanner.Models.Enums;
namespace TripPlanner.Models.ViewModels
{
    public class AvantajePlatforma
    {
        public string Titlu { get; set; } = string.Empty;
        public string Descriere { get; set; } = string.Empty;
    }

    public class ExempluCalatorie
    {
        public string Titlu { get; set; } = string.Empty;
        public string Destinatie { get; set; } = string.Empty;
        public string Perioada { get; set; } = string.Empty;
        public Status Status { get; set; } = Status.DeFacut;
        public int NumarActivitati { get; set; }
        public int NumarParticipanti { get; set; }
    }

    public class Testimonial
    {
        public string Autor { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string Mesaj { get; set; } = string.Empty;
    }

    public class LandingPageViewModel
    {
        public string Titlu { get; set; } = string.Empty;
        public string Subtitlu { get; set; } = string.Empty;
        public List<AvantajePlatforma> Avantaje { get; set; } = new();

        public List<ExempluCalatorie> Exemple { get; set; } = new();
        public List<Testimonial> Testimoniale { get; set; } = new();
    }
}
