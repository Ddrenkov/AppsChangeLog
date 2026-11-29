using System.Security.Claims;
using AppsChangeLog.Models;

namespace AppsChangeLog.Services
{
    public interface IVendorService
    {
        Task<IReadOnlyList<Vendor>?> GetAllAsync(ClaimsPrincipal user);
        Task<Vendor?> GetByIdAsync(int id, ClaimsPrincipal user);
        Task<VendorOperationResult> CreateAsync(Vendor vendor, ClaimsPrincipal user);
        Task<VendorOperationResult> UpdateAsync(int id, Vendor vendor, ClaimsPrincipal user);
        Task<VendorOperationResult> DeleteAsync(int id, ClaimsPrincipal user);
    }
}
