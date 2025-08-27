using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Services
{
    public class SiteService : ISiteService
    {
        private readonly AppDbContext _context;

        public SiteService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Site>> GetAllSitesAsync()
        {
            var sites = await _context.Sites
             .Include(s => s.Client)
             .Include(s => s.Inspector)
             .OrderByDescending(r => r.StartDate)
             .ToListAsync();
            return sites;
        }

        public async Task CreateSiteAsync(Site site)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                await _context.Sites.AddAsync(site);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception("Failed to create site. Please try again.", ex);
            }
        }


        public async Task DeleteSiteAsync(int id)
        {
            var site = await _context.Sites.FindAsync(id);
            if (site != null)
            {
                _context.Sites.Remove(site);
                await _context.SaveChangesAsync();
            }
        }
    }
}
