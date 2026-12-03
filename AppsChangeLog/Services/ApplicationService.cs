using AppsChangeLog.Security;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppEntity = AppsChangeLog.Models.Application;
using AppsChangeLog.Services.Models;

namespace AppsChangeLog.Services
{
    public class ApplicationService : IApplicationService
    {
        private readonly ApplicationDbContext context;
        private readonly UserManager<User> userManager;

        public ApplicationService(ApplicationDbContext context, UserManager<User> userManager)
        {
            this.context = context;
            this.userManager = userManager;
        }

        public async Task<ApplicationSearchResult?> SearchAsync(
            ApplicationSearchOptions options, ClaimsPrincipal user)
        {
            var query = await GetAccessibleQueryAsync(user);
            if (query == null) return null;

            var searchTerm = options.SearchTerm?.Trim();
            if (string.IsNullOrEmpty(searchTerm)) searchTerm = null;
            int? categoryId = options.CategoryId > 0 ? options.CategoryId : null;
            int? vendorId = IsAdmin(user) && options.VendorId > 0 ? options.VendorId : null;

            if (searchTerm != null)
            {
                var name = searchTerm.ToUpperInvariant();
                query = query.Where(a => a.Name.ToUpper().Contains(name));
            }
            if (categoryId.HasValue)
                query = query.Where(a => a.CategoryId == categoryId.Value);
            if (vendorId.HasValue)
                query = query.Where(a => a.VendorId == vendorId.Value);

            var pageSize = options.PageSize is >= 1 and <= 50 ? options.PageSize : 10;
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            var page = Math.Clamp(options.Page, 1, totalPages);
            var items = await WithSummary(query.OrderBy(a => a.Name).ThenBy(a => a.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync();

            return new ApplicationSearchResult
            {
                Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize,
                SearchTerm = searchTerm, CategoryId = categoryId, VendorId = vendorId,
                Categories = await context.ApplicationCategories.AsNoTracking()
                    .OrderBy(c => c.Name).ToListAsync(),
                Vendors = IsAdmin(user) ? await GetVendorsAsync(user) : Array.Empty<Vendor>()
            };
        }

        public async Task<IReadOnlyList<AppEntity>?> GetVisibleAsync(ClaimsPrincipal user)
        {
            var query = await GetAccessibleQueryAsync(user);
            if (query == null) return null;
            return await WithSummary(query).OrderBy(a => a.Name).ThenBy(a => a.Id).ToListAsync();
        }

        public async Task<AppEntity?> GetByIdAsync(int id, ClaimsPrincipal user)
        {
            var query = await GetAccessibleQueryAsync(user);
            if (query == null) return null;
            return await WithSummary(query).FirstOrDefaultAsync(a => a.Id == id);
        }

        private async Task<IQueryable<AppEntity>?> GetAccessibleQueryAsync(ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true) return null;
            var query = context.Applications.AsNoTracking();
            if (user.IsInRole(RoleNames.Administrator)) return query;

            var vendorId = await GetVendorIdAsync(user);
            if (vendorId == null) return null;
            return query.Where(a => a.VendorId == vendorId.Value);
        }

        private static IQueryable<AppEntity> WithSummary(IQueryable<AppEntity> query)
        {
            return query.Include(a => a.Vendor).Include(a => a.Category)
                .Include(a => a.Releases.OrderByDescending(r => r.ReleaseDate)
                    .ThenByDescending(r => r.Id).Take(1));
        }

        public async Task<IReadOnlyList<Vendor>> GetVendorsAsync(ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true)
            {
                return Array.Empty<Vendor>();
            }

            var query = context.Vendors.AsNoTracking();
            if (!user.IsInRole(RoleNames.Administrator))
            {
                var vendorId = await GetVendorIdAsync(user);
                if (vendorId == null)
                {
                    return Array.Empty<Vendor>();
                }

                query = query.Where(v => v.Id == vendorId.Value);
            }

            return await query.OrderBy(v => v.Name).ToListAsync();
        }

        public async Task<ApplicationOperationResult> CreateAsync(AppEntity application, ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return new() { Status = ApplicationOperationStatus.Forbidden };
            }

            var errors = await ValidateAsync(application);
            if (errors.Count > 0)
            {
                return new() { Status = ApplicationOperationStatus.Invalid, Errors = errors };
            }

            var entity = new AppEntity();
            CopyFields(application, entity);
            entity.Releases.Add(new ApplicationRelease
            {
                VersionNumber = entity.CurrVersion,
                ReleaseDate = entity.ReleaseDate,
                ImportInstructions = entity.InstructionsForImport,
                Changes = new List<ReleaseChange>
                {
                    new()
                    {
                        Title = "Initial release changes",
                        Description = entity.WhatWasChanged,
                        Type = ChangeType.Other
                    }
                }
            });
            context.Applications.Add(entity);
            await context.SaveChangesAsync();

            return new() { Status = ApplicationOperationStatus.Success };
        }

        public async Task<ApplicationOperationResult> UpdateAsync(
            int id, AppEntity application, ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true)
            {
                return new() { Status = ApplicationOperationStatus.Forbidden };
            }

            var entity = await context.Applications.FindAsync(id);
            if (entity == null)
            {
                return new() { Status = ApplicationOperationStatus.NotFound };
            }

            if (!IsAdmin(user))
            {
                var vendorId = await GetVendorIdAsync(user);
                if (vendorId == null || entity.VendorId != vendorId.Value)
                {
                    return new() { Status = ApplicationOperationStatus.Forbidden };
                }

                // Vendor users cannot move an application to another vendor.
                application.VendorId = entity.VendorId;
            }

            var errors = await ValidateAsync(application);
            if (errors.Count > 0)
            {
                return new() { Status = ApplicationOperationStatus.Invalid, Errors = errors };
            }

            CopyFields(application, entity);
            await context.SaveChangesAsync();

            return new() { Status = ApplicationOperationStatus.Success };
        }

        public async Task<ApplicationOperationResult> DeleteAsync(int id, ClaimsPrincipal user)
        {
            if (!IsAdmin(user))
            {
                return new() { Status = ApplicationOperationStatus.Forbidden };
            }

            var application = await context.Applications.FindAsync(id);
            if (application == null)
            {
                return new() { Status = ApplicationOperationStatus.NotFound };
            }

            context.Applications.Remove(application);
            await context.SaveChangesAsync();

            return new() { Status = ApplicationOperationStatus.Success };
        }

        private async Task<int?> GetVendorIdAsync(ClaimsPrincipal principal)
        {
            if (!principal.IsInRole(RoleNames.User))
            {
                return null;
            }

            var user = await userManager.GetUserAsync(principal);
            return user?.VendorID;
        }

        private static bool IsAdmin(ClaimsPrincipal user)
        {
            return user.Identity?.IsAuthenticated == true && user.IsInRole(RoleNames.Administrator);
        }

        private async Task<Dictionary<string, string>> ValidateAsync(AppEntity application)
        {
            var errors = new Dictionary<string, string>();
            var validationResults = new List<ValidationResult>();
            Validator.TryValidateObject(
                application, new ValidationContext(application), validationResults, true);

            foreach (var result in validationResults)
            {
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                {
                    errors.TryAdd(member, result.ErrorMessage ?? "Enter a valid value.");
                }
            }

            if (application.ReleaseDate == default)
            {
                errors[nameof(AppEntity.ReleaseDate)] = "Enter a release date.";
            }

            if (!await context.Vendors.AnyAsync(v => v.Id == application.VendorId))
            {
                errors[nameof(AppEntity.VendorId)] = "Select a valid vendor.";
            }

            if (application.CategoryId.HasValue
                && !await context.ApplicationCategories.AnyAsync(c => c.Id == application.CategoryId.Value))
            {
                errors[nameof(AppEntity.CategoryId)] = "Select a valid category.";
            }

            if (application.CurrVersion?.Length > 50)
            {
                errors[nameof(AppEntity.CurrVersion)] = "The version number cannot exceed 50 characters.";
            }

            return errors;
        }

        private static void CopyFields(AppEntity source, AppEntity target)
        {
            target.Name = source.Name.Trim();
            target.WhatWasChanged = source.WhatWasChanged.Trim();
            target.CurrVersion = source.CurrVersion.Trim();
            target.InstructionsForImport = source.InstructionsForImport.Trim();
            target.ReleaseDate = source.ReleaseDate;
            target.VendorId = source.VendorId;
            target.CategoryId = source.CategoryId;
        }
    }
}
