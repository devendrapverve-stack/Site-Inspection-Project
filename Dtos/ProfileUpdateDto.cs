namespace SiteInspectionManagement11.Dtos
{
    public class ProfileUpdateDto
    {
        
        public string? FullName { get; set; }

        public string Email { get; set; }

        public IFormFile ProfileImages { get; set; }
        
        public String ProfileImage { get; set; }  // Add this for displaying current profile image


    }
}
