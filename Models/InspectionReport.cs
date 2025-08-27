using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SiteInspectionManagement11.Enums;

namespace SiteInspectionManagement11.Models
{
    public class InspectionReport
    {

        public int Id { get; set; }


        public int SiteId { get; set; }


        public Site Site { get; set; }


        public int InspectorId { get; set; }

        public int? ClientId { get; set;  }


        [ForeignKey("ClientId")]
       public User Client { get; set; }


        public User Inspector { get; set; }


        [Required(ErrorMessage = "This damage description is required.")]
        [MinLength(5, ErrorMessage = "Minimum five characters are required.")]
        public string? DamageDescription { get; set; }

        public CriticalLevel Criticality { get; set; }


        [Required(ErrorMessage = "This Image is required.")]
        public string? ImagePath { get; set; }


        [Required(ErrorMessage = "This  ProposedSolution is required.")]
        [MinLength(5, ErrorMessage = "Minimum five characters are required.")]
        public string ProposedSolution { get; set; }

        public DateTime CreatedAt { get; set; }



    }
}

