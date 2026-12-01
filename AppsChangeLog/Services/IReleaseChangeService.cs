using System.Security.Claims;
using AppsChangeLog.Models;

namespace AppsChangeLog.Services;

public interface IReleaseChangeService
{
    Task<ReleaseChange?> GetByIdAsync(int id, ClaimsPrincipal user);
    Task<ReleaseChangeOperationResult> CreateAsync(int releaseId, ReleaseChange change, ClaimsPrincipal user);
    Task<ReleaseChangeOperationResult> UpdateAsync(int id, ReleaseChange change, ClaimsPrincipal user);
    Task<ReleaseChangeOperationResult> DeleteAsync(int id, ClaimsPrincipal user);
}
