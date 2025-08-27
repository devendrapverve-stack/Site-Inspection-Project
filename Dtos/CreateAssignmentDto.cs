using SiteInspectionManagement11.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteInspectionManagement11.Dtos
{
    public class CreateAssignmentDto
    {
        [Key]
        [Required]
        public int SiteId { get; set; }  
        
       
        [ForeignKey("InspectorId")]
        public int? InspectorId { get; set; }  // Foreign Key
        public User? Inspector { get; set; }   // Navigation property

        [ForeignKey("ClientId")]

        public int? ClientId { get; set; }   // Foreign Key
        public User? Client  { get; set; }   // Navigation property

        public DateTime StartDate { get; set; } = DateTime.UtcNow;

        public DateTime? EndDate { get; set; }

        //Add these for display purposes
        public string? SiteName { get; set; }
        public string? Location { get; set; }
        public string? InspectorName { get; set; }

        public string? InspectorPhone { get; set; }
        public string? ClientName { get; set; }

        public string? ClientPhone { get; set;  }

        public string? ImagePath { get; set; }
    }
}
