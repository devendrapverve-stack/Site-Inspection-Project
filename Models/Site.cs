using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Org.BouncyCastle.Asn1.Crmf;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteInspectionManagement11.Models
{
    public class Site
    {
        [Key]
        public int Id { get; set; }


        [Required(ErrorMessage = "This site name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string Name { get; set; }


        [Required(ErrorMessage = "This location name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string Location { get; set; }

        [Required(ErrorMessage = "This discription  is required.")]
        [MinLength(5, ErrorMessage = "Minimum five characters are required.")]
        public string Description { get; set; }

        [ForeignKey("InspectorId")]
        public int? InspectorId { get; set; }  // Foreign Key
        public User? Inspector { get; set; }   // Navigation property

        [ForeignKey("ClientId")]

        public int? ClientId { get; set; }   // Foreign Key
        public User? Client { get; set; }   // Navigation property



        [Required(ErrorMessage = "This  start date  is required.")]
        public DateTime? StartDate { get; set; }

        [Required(ErrorMessage = "This  End date  is required.")]
        public DateTime? EndDate { get; set; }


        //[Required(ErrorMessage = "This Image  is required.")]
        [Display(Name = "Site Image")]
        public string? ImagePath { get; set; }


        [Required(ErrorMessage = "This Image  is required.")]
        [NotMapped]
        [Display(Name = "Upload Image")]
        public IFormFile? ImageFile { get; set; }

        // Navigation
        //  public ICollection<Assignment>? Assignments { get; set; }
        public ICollection<InspectionReport>? InspectionReports { get; set; }
         
    }

}


