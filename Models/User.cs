using Microsoft.EntityFrameworkCore.Metadata.Internal;
using SiteInspectionManagement11.Enums;
using System.ComponentModel.DataAnnotations;

namespace SiteInspectionManagement11.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "This first name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string? FirstName { get; set; }

        [Required(ErrorMessage = "This last name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string? LastName { get; set; }

        [Required(ErrorMessage = "This address name  is required.")]
        [MinLength(2, ErrorMessage = "Minimum two characters are required.")]
        public string? Address { get; set;  }

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid email address.")]
        public string? Email { get; set; }
        public string? PasswordHash { get; set; }
        public String? ProfileImage { get; set; }        // Add this for displaying current profile image
        public UserRole Role { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits.")]
        public string Phone { get; set; }

        public string? EmailVerificationToken { get; set; }
        public DateTime? EmailVerificationTokenExpiry { get; set; }
        public bool EmailConfirmed { get; set; } = false;

        // Navigation
      //  public ICollection<Assignment>? Assignments { get; set; }
        public ICollection<InspectionReport>? InspectionReports { get; set; }
    }
}
