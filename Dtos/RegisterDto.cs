using System.ComponentModel.DataAnnotations;

namespace SiteInspectionManagement11.Dtos
{
    public class RegisterDto
    {
        [Required(ErrorMessage = "This first name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "This last name is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "This address is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string Address { get; set; }

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits.")]
        public string Phone { get; set; }

        //[Required]
        //[RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{5,}$",
        // ErrorMessage = "Password must be at least 5 characters long, with at least one letter, one digit, and one special character.")]
        //public string Password { get; set; }

        //[Required]
        //[DataType(DataType.Password)]
        //[Compare("Password", ErrorMessage = "Passwords do not match.")]
        //public string ConfirmPassword { get; set; }

        [Required(ErrorMessage = "Please select a role.")]
        public string Role { get; set; }

        [Required]
        public IFormFile? ProfileImage { get; set; }
    }
}
