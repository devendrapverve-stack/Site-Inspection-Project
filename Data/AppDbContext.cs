using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Data
{
    namespace SiteInspectionManagement.Data
    {
        public class AppDbContext : DbContext
        {
            public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
            {
            }
            public DbSet<User> Users { get; set; }
            public DbSet<Site> Sites { get; set; }

            public DbSet<InspectionReport> InspectionReports { get; set; }

            public DbSet<Client> Clients { get; set; }

            public DbSet<Inspector> Inspectors { get; set; }

            public DbSet<ReassessmentRequest> ReassessmentRequests { get; set; }

           //  public DbSet<Assignment> Assignments { get; set; }

            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                base.OnModelCreating(modelBuilder);

                modelBuilder.Entity<User>()
                    .HasIndex(u => u.Email)
                    .IsUnique(); // enforce unique email

          

                // Client relationships
                modelBuilder.Entity<Client>()
                    .HasOne(c => c.User)
                    .WithMany()
                    .HasForeignKey(c => c.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                modelBuilder.Entity<Client>()
                    .HasOne(c => c.Site)
                    .WithMany()
                    .HasForeignKey(c => c.SiteId)
                    .OnDelete(DeleteBehavior.SetNull);

               // Inspector relationships
                modelBuilder.Entity<Inspector>()
                    .HasOne(i => i.User)
                    .WithMany()
                    .HasForeignKey(i => i.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                modelBuilder.Entity<Inspector>()
                    .HasMany(i => i.Clients)
                    .WithOne()
                    .HasForeignKey(c => c.InspectorId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Configure Client-Inspector relationship
                modelBuilder.Entity<Client>()
                    .HasOne(c => c.Inspector)
                    .WithMany(i => i.Clients)              // Assuming Inspector has ICollection<Client> Clients
                    .HasForeignKey(c => c.InspectorId)
                    .OnDelete(DeleteBehavior.SetNull);     // Or Restrict/Cascade as needed


                //    Relationship: InspectionReport → Inspector(User)
                modelBuilder.Entity<InspectionReport>()
                    .HasOne(ir => ir.Inspector)
                    .WithMany()
                    .HasForeignKey(ir => ir.InspectorId)
                    .OnDelete(DeleteBehavior.Restrict);

         //   Relationship: InspectionReport → Client(User)
                modelBuilder.Entity<InspectionReport>()
                    .HasOne(ir => ir.Client)
                    .WithMany()
                    .HasForeignKey(ir => ir.ClientId)
                    .OnDelete(DeleteBehavior.Restrict);
                                
            }

        }
    }
}
