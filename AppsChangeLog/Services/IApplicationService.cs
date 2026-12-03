using System.Security.Claims;
using AppsChangeLog.Models;
using AppEntity = AppsChangeLog.Models.Application;
using AppsChangeLog.Services.Models;

namespace AppsChangeLog.Services
{
    public interface IApplicationService
    {
        Task<ApplicationSearchResult?> SearchAsync(ApplicationSearchOptions options, ClaimsPrincipal user);
        Task<IReadOnlyList<AppEntity>?> GetVisibleAsync(ClaimsPrincipal user);
        Task<AppEntity?> GetByIdAsync(int id, ClaimsPrincipal user);
        Task<IReadOnlyList<Vendor>> GetVendorsAsync(ClaimsPrincipal user);
        Task<ApplicationOperationResult> CreateAsync(AppEntity application, ClaimsPrincipal user);
        Task<ApplicationOperationResult> UpdateAsync(int id, AppEntity application, ClaimsPrincipal user);
        Task<ApplicationOperationResult> DeleteAsync(int id, ClaimsPrincipal user);
    }
}
