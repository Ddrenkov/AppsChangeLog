using AppsChangeLog.Security;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Services
{
    public class VendorService : IVendorService
    {
        private readonly ApplicationDbContext context;

        public VendorService(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<IReadOnlyList<Vendor>?> GetAllAsync(ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return null;
            }

            return await context.Vendors
                .AsNoTracking()
                .OrderBy(v => v.Name)
                .ToListAsync();
        }

        public async Task<Vendor?> GetByIdAsync(int id, ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return null;
            }

            return await context.Vendors
                .AsNoTracking()
                .Include(v => v.Applications)
                    .ThenInclude(a => a.Releases.OrderByDescending(r => r.ReleaseDate)
                        .ThenByDescending(r => r.Id).Take(1))
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<VendorOperationResult> CreateAsync(Vendor vendor, ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return new() { Status = VendorOperationStatus.Forbidden };
            }

            var errors = Validate(vendor);
            if (errors.Count > 0)
            {
                return new() { Status = VendorOperationStatus.Invalid, Errors = errors };
            }

            // Copy only the fields managed by the vendor form.
            var entity = new Vendor();
            CopyFields(vendor, entity);

            context.Vendors.Add(entity);
            await context.SaveChangesAsync();

            return new() { Status = VendorOperationStatus.Success };
        }

        public async Task<VendorOperationResult> UpdateAsync(
            int id, Vendor vendor, ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return new() { Status = VendorOperationStatus.Forbidden };
            }

            var entity = await context.Vendors.FindAsync(id);
            if (entity == null)
            {
                return new() { Status = VendorOperationStatus.NotFound };
            }

            var errors = Validate(vendor);
            if (errors.Count > 0)
            {
                return new() { Status = VendorOperationStatus.Invalid, Errors = errors };
            }

            CopyFields(vendor, entity);
            await context.SaveChangesAsync();

            return new() { Status = VendorOperationStatus.Success };
        }

        public async Task<VendorOperationResult> DeleteAsync(int id, ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return new() { Status = VendorOperationStatus.Forbidden };
            }

            var vendor = await context.Vendors.FindAsync(id);
            if (vendor == null)
            {
                return new() { Status = VendorOperationStatus.NotFound };
            }

            var hasApplications = await context.Applications.AnyAsync(a => a.VendorId == id);
            var hasUsers = await context.Users.AnyAsync(u => u.VendorID == id);

            if (hasApplications || hasUsers)
            {
                return new()
                {
                    Status = VendorOperationStatus.Invalid,
                    Errors = new Dictionary<string, string>
                    {
                        [string.Empty] = "Cannot delete a vendor that has applications or users."
                    }
                };
            }

            context.Vendors.Remove(vendor);
            await context.SaveChangesAsync();

            return new() { Status = VendorOperationStatus.Success };
        }

        private static bool IsAdmin(ClaimsPrincipal user)
        {
            return user.Identity?.IsAuthenticated == true && user.IsInRole(RoleNames.Administrator);
        }

        private static Dictionary<string, string> Validate(Vendor vendor)
        {
            var errors = new Dictionary<string, string>();
            var validationResults = new List<ValidationResult>();
            Validator.TryValidateObject(
                vendor, new ValidationContext(vendor), validationResults, true);

            foreach (var result in validationResults)
            {
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                {
                    errors.TryAdd(member, result.ErrorMessage ?? "Enter a valid value.");
                }
            }

            return errors;
        }

        private static void CopyFields(Vendor source, Vendor target)
        {
            target.Name = source.Name.Trim();
            target.ContactEmail = string.IsNullOrWhiteSpace(source.ContactEmail)
                ? null
                : source.ContactEmail.Trim();
        }
    }
}
