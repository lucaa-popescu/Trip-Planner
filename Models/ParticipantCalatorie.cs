using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public class ParticipantCalatorie
    {
        [Display(Name = "Calatorie")]
        public int CalatorieId { get; set; }
        public Calatorie? Calatorie { get; set; }

        [Required(ErrorMessage = "Utilizatorul este obligatoriu.")]
        [Display(Name = "Utilizator")]
        public string UtilizatorId { get; set; } = string.Empty;
        public Utilizator? Utilizator { get; set; }

        [Required(ErrorMessage = "Rolul in calatorie este obligatoriu.")]
        [Display(Name = "Rol in calatorie")]
        public string Rol { get; set; } = "Participant";
    }
}
