using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Services
{
    public interface ISiteService
    {
        Task<IEnumerable<Site>> GetAllSitesAsync();
        Task CreateSiteAsync(Site site);
        Task DeleteSiteAsync(int id);


    }
}
