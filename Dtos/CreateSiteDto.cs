// Dtos/CreateSiteDto.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace SiteInspectionManagement11.Dtos
{
    public class CreateSiteDto
    {
       
        public string Name { get; set; }


        public string Location { get; set; }

       
        public string Description { get; set; }


      
        public DateTime StartDate { get; set; } = DateTime.UtcNow;

       
        public DateTime? EndDate { get; set; }

        [Display(Name = "Upload Image")]
        public IFormFile? ImageFile { get; set; }

    
        public string? ImagePath { get; set; }
    }
}
