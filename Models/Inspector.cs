namespace SiteInspectionManagement11.Models
{
    public class Inspector
    {
        public int Id { get; set; }

        

        // User relationship
        public int UserId { get; set; }
        public User User { get; set; }

        // Clients assigned to this inspector
        public ICollection<Client> Clients { get; set; } = new List<Client>(); //--------------------Add table ---------------Foreign Key-----------
    }
}
