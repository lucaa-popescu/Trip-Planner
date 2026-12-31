using System.ComponentModel.DataAnnotations;
using TripPlanner.Models.Enums;

namespace TripPlanner.Models
{
    public class Activitate : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Lipseste titlul activitatii.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Titlul activitatii trebuie sa aiba intre 3 si 200 de caractere.")]
        [Display(Name = "Titlu activitate")]
        public string Titlu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea activitatii este obligatorie.")]
        [StringLength(1000, ErrorMessage = "Descrierea activitatii nu poate depasi 1000 de caractere.")]
        [Display(Name = "Descriere")]
        public string Descriere { get; set; } = string.Empty;

        [DataType(DataType.DateTime)]
        [Display(Name = "Data activitate")]
        public DateTime? DataActivitate { get; set; }

        [Required(ErrorMessage = "Start date is required.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Data inceput")]
        public DateTime? DataInceput { get; set; }

        [Required(ErrorMessage = "End date is required.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Data finalizare")]
        public DateTime? DataFinalizare { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ultima modificare")]
        public DateTime? DataUltimeiModificari { get; set; }

        [Required(ErrorMessage = "Statusul activitatii este obligatoriu.")]
        [Display(Name = "Status activitate")]
        public Status Status { get; set; } = Status.DeFacut;

        [StringLength(500)]
        [Display(Name = "Fișier media")]
        public string? MediaPath { get; set; }

        [StringLength(500)]
        [Display(Name = "Link embed (YouTube / Vimeo)")]
        public string? MediaEmbedUrl { get; set; }

        [Required]
        [Display(Name = "Calatorie")]
        public int CalatorieId { get; set; }
        public Calatorie? Calatorie { get; set; }

        [Display(Name = "AtribuitaUser")]
        public string? UtilizatorAtribuitId { get; set; }
        public Utilizator? UtilizatorAtribuit { get; set; }

        public ICollection<Comentariu> Comentarii { get; set; } = new List<Comentariu>();

        public ICollection<ActivitateMedia> MediaItems { get; set; } = new List<ActivitateMedia>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DataInceput.HasValue && DataFinalizare.HasValue && DataFinalizare.Value <= DataInceput.Value)
            {
                yield return new ValidationResult(
                    "End date must be after the start date.",
                    new[] { nameof(DataFinalizare) });
            }
        }
    }
}