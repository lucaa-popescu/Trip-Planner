using System.ComponentModel.DataAnnotations;
using TripPlanner.Models.Enums;

namespace TripPlanner.Models
{
    public class Calatorie : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Lipseste titlul calatoriei.")]
        [StringLength(100)]
        public string Titlu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Calatoria trebuie sa aiba o destinatie.")]
        [StringLength(50)]
        public string Destinatie { get; set; } = string.Empty;

        [Required(ErrorMessage = "Calatoria trebuie sa aiba o descriere.")]
        [StringLength(500)]
        public string Descriere { get; set; } = string.Empty;

        [Required(ErrorMessage = "Data de inceput a calatoriei este obligatorie.")]
        [DataType(DataType.Date)]
        [Display(Name = "Data inceput")]
        public DateTime DataInceput { get; set; }

        [Required(ErrorMessage = "Data de finalizare a calatoriei este obligatorie.")]
        [DataType(DataType.Date)]
        [Display(Name = "Data sfarsit")]
        public DateTime DataSfarsit { get; set; }

        [Required]
        public string AutorId { get; set; } = string.Empty;
        public Utilizator? Autor { get; set; }

        [StringLength(100, ErrorMessage = "Url ul fisierului poate avea maxim 100 caractere")]
        [Display(Name = "Poza/video calatorie")]
        public string? UrlMedia { get; set; }

        [Display(Name = "Tip media")]
        public Media? Media { get; set; }

        public ICollection<ParticipantCalatorie> Participanti { get; set; } = new List<ParticipantCalatorie>();
        public ICollection<Activitate> Activitati { get; set; } = new List<Activitate>();
    
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DataSfarsit < DataInceput)
            {
                yield return new ValidationResult("Data de sfârșit nu poate fi înaintea datei de început", new[] { nameof(DataSfarsit) });
            }
        }
    }
}