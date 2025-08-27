using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteInspectionManagement11.Models
{
    public class ReassessmentRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ReportId { get; set; }

        [Required(ErrorMessage = "This valid reason is required.")]
        [MinLength(5, ErrorMessage = "Minimum five characters are required.")]
        public string? Reason { get; set; }

        [ForeignKey("InspectorId")]
        public int? InspectorId { get; set; }  // Foreign Key
        public User? Inspector { get; set; }   // Navigation property

        [ForeignKey("ClientId")]

        public int? ClientId { get; set; }   // Foreign Key
        public User? Client { get; set; }   // Navigation property

        public DateTime RequestedAt { get; set; } = DateTime.Now;

    }

}
