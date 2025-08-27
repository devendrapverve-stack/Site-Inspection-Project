using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Repository
{
    public interface ISiteRepository
    {   
        Task CreateSiteAsync(Site site);
        Task DeleteSiteAsync(int id);

        Task UpdateSiteAsnc(int id);

    }
}
