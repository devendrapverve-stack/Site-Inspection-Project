using Microsoft.AspNetCore.Mvc.Rendering;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;
using SiteInspectionManagement11.Services;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteInspectionManagement11.Dtos
{
    public class CreateInspectionReportDto
    {

        [Required(ErrorMessage = "This site is required.")]
        public int? SiteId { get; set; }


        [Required(ErrorMessage = "This damage description is required.")]
        [MinLength(5, ErrorMessage = "Minimum five characters are required.")]
        public string? DamageDescription { get; set; }


        [Required(ErrorMessage = "Please select a criticality level.")]
        public CriticalLevel? Criticality { get; set; }

        public int InspectorId { get; set; }      

        public int ClientId { get; set; }


        [Required(ErrorMessage = "This Image is required.")]
        public IFormFile? Image { get; set; }
        public string? ImagePath { get; set; }     //Add Image in Damage Part


        [Required(ErrorMessage = "This  ProposedSolution is required.")]
        [MinLength(5, ErrorMessage = "Minimum five characters are required.")]
        public string ProposedSolution { get; set; }      

        public User? Inspector { get; set; }  // Navigation property

       
        public List<SelectListItem>? Sites { get; set; }

       
        public List<SelectListItem>? Inspectors { get; set; }

    }
    }
