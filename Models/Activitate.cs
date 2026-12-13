using System.ComponentModel.DataAnnotations;
using TripPlanner.Models.Enums;

namespace TripPlanner.Models
{
    public class Activitate
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Lipseste titlul activitatii.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Titlul activitatii trebuie sa aiba intre 3 si 200 de caractere.")]
        [Display(Name = "Titlu activitate")]
        public string Titlu { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Descrierea activitatii nu poate depasi 1000 de caractere.")]
        [Display(Name = "Descriere")]
        public string? Descriere { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Data activitate")]
        public DateTime? DataActivitate { get; set; }

        [Display(Name = "Status activitate")]
        public Status Status { get; set; } = Status.DeFacut;

        [Required]
        [Display(Name = "Calatorie")]
        public int CalatorieId { get; set; }
        public Calatorie? Calatorie { get; set; }

        [Display(Name = "AtribuitaUser")]
        public string? UtilizatorAtribuitId { get; set; }
        public Utilizator? UtilizatorAtribuit { get; set; }

        public ICollection<Comentariu> Comentarii { get; set; } = new List<Comentariu>();
    }
}
