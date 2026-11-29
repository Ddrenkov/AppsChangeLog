using System.Security.Claims;
using AppsChangeLog.Models;

namespace AppsChangeLog.Services
{
    public interface IReleaseService
    {
        Task<IReadOnlyList<ApplicationRelease>?> GetByApplicationAsync(
            int applicationId, ClaimsPrincipal user);

        Task<ApplicationRelease?> GetByIdAsync(int id, ClaimsPrincipal user);

        Task<ReleaseOperationResult> CreateAsync(
            int applicationId, ApplicationRelease release, ClaimsPrincipal user);

        Task<ReleaseOperationResult> UpdateAsync(
            int id, ApplicationRelease release, ClaimsPrincipal user);
    }
}
