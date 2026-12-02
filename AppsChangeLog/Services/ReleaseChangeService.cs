using AppsChangeLog.Security;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Services;

public class ReleaseChangeService : IReleaseChangeService
{
    private readonly ApplicationDbContext context;
    private readonly IReleaseService releaseService;

    public ReleaseChangeService(ApplicationDbContext context, IReleaseService releaseService)
    {
        this.context = context;
        this.releaseService = releaseService;
    }

    public async Task<ReleaseChange?> GetByIdAsync(int id, ClaimsPrincipal user)
    {
        if (!CanManage(user)) return null;
        var change = await context.ReleaseChanges.AsNoTracking()
            .Include(c => c.Release).FirstOrDefaultAsync(c => c.Id == id);
        if (change == null || await releaseService.GetByIdAsync(change.ReleaseId, user) == null)
            return null;
        return change;
    }

    public async Task<ReleaseChangeOperationResult> CreateAsync(
        int releaseId, ReleaseChange change, ClaimsPrincipal user)
    {
        if (!CanManage(user)) return new() { Status = ReleaseChangeOperationStatus.Forbidden };
        if (await releaseService.GetByIdAsync(releaseId, user) == null)
            return new() { Status = ReleaseChangeOperationStatus.NotFound };

        var entity = new ReleaseChange { ReleaseId = releaseId };
        CopyFields(change, entity);
        var errors = Validate(entity);
        if (errors.Count > 0)
            return new() { Status = ReleaseChangeOperationStatus.Invalid, Errors = errors };

        context.ReleaseChanges.Add(entity);
        await context.SaveChangesAsync();
        return new() { Status = ReleaseChangeOperationStatus.Success, ChangeId = entity.Id, ReleaseId = releaseId };
    }

    public async Task<ReleaseChangeOperationResult> UpdateAsync(
        int id, ReleaseChange change, ClaimsPrincipal user)
    {
        if (!CanManage(user)) return new() { Status = ReleaseChangeOperationStatus.Forbidden };
        var entity = await context.ReleaseChanges.FindAsync(id);
        if (entity == null || await releaseService.GetByIdAsync(entity.ReleaseId, user) == null)
            return new() { Status = ReleaseChangeOperationStatus.NotFound };

        var candidate = new ReleaseChange();
        CopyFields(change, candidate);
        var errors = Validate(candidate);
        if (errors.Count > 0)
            return new() { Status = ReleaseChangeOperationStatus.Invalid, Errors = errors };

        CopyFields(candidate, entity);
        await context.SaveChangesAsync();
        return new() { Status = ReleaseChangeOperationStatus.Success, ChangeId = entity.Id, ReleaseId = entity.ReleaseId };
    }

    public async Task<ReleaseChangeOperationResult> DeleteAsync(int id, ClaimsPrincipal user)
    {
        if (!CanManage(user)) return new() { Status = ReleaseChangeOperationStatus.Forbidden };
        var entity = await context.ReleaseChanges.FindAsync(id);
        if (entity == null || await releaseService.GetByIdAsync(entity.ReleaseId, user) == null)
            return new() { Status = ReleaseChangeOperationStatus.NotFound };

        context.ReleaseChanges.Remove(entity);
        await context.SaveChangesAsync();
        return new() { Status = ReleaseChangeOperationStatus.Success, ChangeId = id, ReleaseId = entity.ReleaseId };
    }

    private static bool CanManage(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
        && (user.IsInRole(RoleNames.Administrator) || user.IsInRole(RoleNames.User));

    private static void CopyFields(ReleaseChange source, ReleaseChange target)
    {
        target.Title = source.Title?.Trim() ?? string.Empty;
        target.Description = source.Description?.Trim() ?? string.Empty;
        target.Type = source.Type;
    }

    private static Dictionary<string, string> Validate(ReleaseChange change)
    {
        var errors = new Dictionary<string, string>();
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(change, new ValidationContext(change), results, true);
        foreach (var result in results)
            foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                errors.TryAdd(member, result.ErrorMessage ?? "Enter a valid value.");
        return errors;
    }
}
