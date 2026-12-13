using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public class Utilizator : IdentityUser
    {
        [Required(ErrorMessage = "Numele este obligatoriu.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Numele trebuie sa aiba intre 3 si 100 de caractere.")]
        [Display(Name = "Nume Prenume")]
        public string Nume { get; set; } = string.Empty;

        [Display(Name = "Contul de utilizator activ")]
        public bool ContActiv { get; set; } = true;

        public ICollection<Calatorie> Calatorii { get; set; } = new List<Calatorie>();
        public ICollection<ParticipantCalatorie> ParticipantiCalatorii { get; set; } = new List<ParticipantCalatorie>();
        public ICollection<Activitate> Activitati { get; set; } = new List<Activitate>();
        public ICollection<Comentariu> Comentarii { get; set; } = new List<Comentariu>(); 
    }
}
