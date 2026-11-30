using System.Security.Claims;
using AppsChangeLog.Models;

namespace AppsChangeLog.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<ApplicationCategory>?> GetAllAsync(ClaimsPrincipal user);
    Task<IReadOnlyList<ApplicationCategory>> GetOptionsAsync(ClaimsPrincipal user);
    Task<ApplicationCategory?> GetByIdAsync(int id, ClaimsPrincipal user);
    Task<CategoryOperationResult> CreateAsync(string name, ClaimsPrincipal user);
    Task<CategoryOperationResult> UpdateAsync(int id, string name, ClaimsPrincipal user);
    Task<CategoryOperationResult> DeleteAsync(int id, ClaimsPrincipal user);
}
