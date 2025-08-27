using System.ComponentModel.DataAnnotations;

namespace SiteInspectionManagement11.Dtos
{
    public class SetPasswordDto
    {
        public string Email { get; set; }
        public string Token { get; set; }

        [Required]
        [Display(Name = "Password")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{5,}$",
        ErrorMessage = "Password must be at least 5 characters long, with at least one letter, one digit, and one special character.")]
        public string NewPassword { get; set; }


        [Required]
        [Display(Name = "ConfirmPassword")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }
    }
}
