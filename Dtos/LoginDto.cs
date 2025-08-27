using System.ComponentModel.DataAnnotations;

namespace SiteInspectionManagement11.Dtos
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; }
        public string Password { get; set; }
    }
}
