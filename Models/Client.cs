using SiteInspectionManagement11.Models;
using System.ComponentModel.DataAnnotations;

public class Client
{
    public int Id { get; set; }
 

    // Only ONE user relationship
    public int UserId { get; set; }
    public User User { get; set; }

    // Site relationship (if needed)
    public int? SiteId { get; set; }
    public Site? Site { get; set; }  //----------------Add Table ---------Foreign Key----------------------

    public int? InspectorId { get; set; }
    public Inspector? Inspector { get; set; }


    [Required]
    public string FirstName { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; }

    [Required]
    public string PasswordHash { get; set; }
    
}
