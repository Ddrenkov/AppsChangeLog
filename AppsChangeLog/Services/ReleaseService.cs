using AppsChangeLog.Security;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Services
{
    public class ReleaseService : IReleaseService
    {
        private readonly ApplicationDbContext context;
        private readonly IApplicationService applicationService;

        public ReleaseService(
            ApplicationDbContext context, IApplicationService applicationService)
        {
            this.context = context;
            this.applicationService = applicationService;
        }

        public async Task<IReadOnlyList<ApplicationRelease>?> GetByApplicationAsync(
            int applicationId, ClaimsPrincipal user)
        {
            var application = await applicationService.GetByIdAsync(applicationId, user);
            if (application == null)
            {
                return null;
            }

            return await context.ApplicationReleases
                .AsNoTracking()
                .Where(r => r.ApplicationId == applicationId)
                .Include(r => r.Changes)
                .OrderByDescending(r => r.ReleaseDate)
                .ThenByDescending(r => r.Id)
                .ToListAsync();
        }

        public async Task<ApplicationRelease?> GetByIdAsync(int id, ClaimsPrincipal user)
        {
            if (!CanManageReleases(user))
            {
                return null;
            }

            var release = await context.ApplicationReleases
                .AsNoTracking()
                .Include(r => r.Application)
                    .ThenInclude(a => a.Vendor)
                .Include(r => r.Changes)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (release == null
                || await applicationService.GetByIdAsync(release.ApplicationId, user) == null)
            {
                return null;
            }

            return release;
        }

        public async Task<ReleaseOperationResult> CreateAsync(
            int applicationId, ApplicationRelease release, ClaimsPrincipal user)
        {
            if (!CanManageReleases(user))
            {
                return new() { Status = ReleaseOperationStatus.Forbidden };
            }

            if (await applicationService.GetByIdAsync(applicationId, user) == null)
            {
                return new() { Status = ReleaseOperationStatus.NotFound };
            }

            // Ignore posted IDs, navigation properties and nested changes.
            var entity = new ApplicationRelease { ApplicationId = applicationId };
            CopyFields(release, entity);

            var errors = await ValidateAsync(entity);
            if (errors.Count > 0)
            {
                return new() { Status = ReleaseOperationStatus.Invalid, Errors = errors };
            }

            context.ApplicationReleases.Add(entity);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsDuplicateVersion(exception))
            {
                context.Entry(entity).State = EntityState.Detached;
                return DuplicateVersion();
            }

            return new() { Status = ReleaseOperationStatus.Success, ReleaseId = entity.Id };
        }

        public async Task<ReleaseOperationResult> UpdateAsync(
            int id, ApplicationRelease release, ClaimsPrincipal user)
        {
            if (!CanManageReleases(user))
            {
                return new() { Status = ReleaseOperationStatus.Forbidden };
            }

            var entity = await context.ApplicationReleases.FindAsync(id);
            if (entity == null
                || await applicationService.GetByIdAsync(entity.ApplicationId, user) == null)
            {
                return new() { Status = ReleaseOperationStatus.NotFound };
            }

            // Keep the existing application even if another ApplicationId is posted.
            var candidate = new ApplicationRelease
            {
                Id = entity.Id,
                ApplicationId = entity.ApplicationId
            };
            CopyFields(release, candidate);

            var errors = await ValidateAsync(candidate);
            if (errors.Count > 0)
            {
                return new() { Status = ReleaseOperationStatus.Invalid, Errors = errors };
            }

            var originalValues = context.Entry(entity).CurrentValues.Clone();
            CopyFields(candidate, entity);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsDuplicateVersion(exception))
            {
                context.Entry(entity).CurrentValues.SetValues(originalValues);
                context.Entry(entity).State = EntityState.Unchanged;
                return DuplicateVersion();
            }

            return new() { Status = ReleaseOperationStatus.Success, ReleaseId = entity.Id };
        }

        private async Task<Dictionary<string, string>> ValidateAsync(ApplicationRelease release)
        {
            var errors = new Dictionary<string, string>();
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(release, new ValidationContext(release), results, true);

            foreach (var result in results)
            {
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                {
                    errors.TryAdd(member, result.ErrorMessage ?? "Enter a valid value.");
                }
            }

            if (release.ReleaseDate == default)
            {
                errors[nameof(ApplicationRelease.ReleaseDate)] = "Enter a release date.";
            }

            if (!errors.ContainsKey(nameof(ApplicationRelease.VersionNumber)))
            {
                var duplicate = await context.ApplicationReleases.AnyAsync(r =>
                    r.ApplicationId == release.ApplicationId
                    && r.VersionNumber == release.VersionNumber
                    && r.Id != release.Id);

                if (duplicate)
                {
                    errors[nameof(ApplicationRelease.VersionNumber)] =
                        "This application already has a release with that version number.";
                }
            }

            return errors;
        }

        private static bool CanManageReleases(ClaimsPrincipal user)
        {
            return user.Identity?.IsAuthenticated == true
                && (user.IsInRole(RoleNames.Administrator) || user.IsInRole(RoleNames.User));
        }

        private static void CopyFields(ApplicationRelease source, ApplicationRelease target)
        {
            target.VersionNumber = source.VersionNumber?.Trim() ?? string.Empty;
            target.ReleaseDate = source.ReleaseDate;
            target.ImportInstructions = source.ImportInstructions?.Trim() ?? string.Empty;
        }

        private static bool IsDuplicateVersion(DbUpdateException exception)
        {
            return exception.InnerException is SqlException sqlException
                && sqlException.Number is 2601 or 2627
                && sqlException.Message.Contains(
                    "IX_ApplicationReleases_ApplicationId_VersionNumber",
                    StringComparison.OrdinalIgnoreCase);
        }

        private static ReleaseOperationResult DuplicateVersion()
        {
            return new()
            {
                Status = ReleaseOperationStatus.Invalid,
                Errors = new Dictionary<string, string>
                {
                    [nameof(ApplicationRelease.VersionNumber)] =
                        "This application already has a release with that version number."
                }
            };
        }
    }
}
