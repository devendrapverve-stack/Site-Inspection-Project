using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Repository
{
    public class SiteRepository : ISiteRepository
    {

        private readonly AppDbContext _context;

        public SiteRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task CreateSiteAsync(Site site)
        {
            await _context.Sites.AddAsync(site);
            await _context.SaveChangesAsync();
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

        public async Task UpdateSiteAsnc(int id)
        {
            var site = await _context.Sites.FindAsync(id);
            await _context.SaveChangesAsync();
        }
    }
    }

