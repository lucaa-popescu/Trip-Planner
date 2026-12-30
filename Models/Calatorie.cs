using System.ComponentModel.DataAnnotations;
using TripPlanner.Models.Enums;

namespace TripPlanner.Models
{
    public class Calatorie : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Trip must have a title.")]
        [StringLength(100)]
        public string Titlu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trip must have a destination.")]
        [StringLength(50)]
        public string Destinatie { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trip must have a description.")]
        [StringLength(500)]
        public string Descriere { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trip must have a start date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Start date")]
        public DateTime? DataInceput { get; set; }

        [Required(ErrorMessage = "Trip must have an end date.")]
        [DataType(DataType.Date)]
        [Display(Name = "End date")]
        public DateTime? DataSfarsit { get; set; }

        [Required]
        public string AutorId { get; set; } = string.Empty;
        public Utilizator? Autor { get; set; }

        [StringLength(100, ErrorMessage = "Media URL can have 100 characters at most.")]
        [Display(Name = "Trip photo/video")]
        public string? UrlMedia { get; set; }

        [Display(Name = "Media type")]
        public Media? Media { get; set; }

        public ICollection<ParticipantCalatorie> Participanti { get; set; } = new List<ParticipantCalatorie>();
        public ICollection<Activitate> Activitati { get; set; } = new List<Activitate>();
    
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DataInceput.HasValue && DataSfarsit.HasValue && DataSfarsit.Value.Date < DataInceput.Value.Date)
            {
                yield return new ValidationResult("The trip did not start yet.", new[] { nameof(DataSfarsit) });
            }
        }
    }
}