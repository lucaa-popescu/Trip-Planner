using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public class Comentariu
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Comentariul nu poate fi gol.")]
        [StringLength(500, MinimumLength = 1, ErrorMessage = "Comentariul trebuie sa aiba intre 1 si 500 de caractere.")]
        [Display(Name = "Comentariu")]
        public string Text { get; set; } = string.Empty;

        [Display(Name = "Data activitatii")]
        public int ActivitateId { get; set; }
        public Activitate? Activitate { get; set; }

        [Display(Name = "Autor comentariu")]
        public string AutorId { get; set; } = string.Empty;
        public Utilizator? Autor { get; set; }
    }
}
