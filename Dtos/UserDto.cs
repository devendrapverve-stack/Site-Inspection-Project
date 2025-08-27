using System.ComponentModel.DataAnnotations;

namespace SiteInspectionManagement11.Dtos
{
    public class UserDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "This first name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string FirstName { get; set; } = null!;

        [Required(ErrorMessage = "This last name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string LastName { get; set; } = null!;

        [Required(ErrorMessage = "This address  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string Address { get; set; } = null!;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = null!;
      
        public string? EmailVerificationToken { get; set; }

        [Required(ErrorMessage = "Profile Image is required.")]
        public string? ProfileImage { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits.")]
        public string Phone { get; set; } = null!;
        public string Role { get; set; } = null!;
    }
}
