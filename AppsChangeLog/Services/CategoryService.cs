using AppsChangeLog.Security;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Services;

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext context;

    public CategoryService(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<IReadOnlyList<ApplicationCategory>?> GetAllAsync(ClaimsPrincipal user)
    {
        if (!IsAdmin(user)) return null;

        return await context.ApplicationCategories.AsNoTracking()
            .OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<IReadOnlyList<ApplicationCategory>> GetOptionsAsync(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true
            || (!user.IsInRole(RoleNames.Administrator) && !user.IsInRole(RoleNames.User)))
        {
            return Array.Empty<ApplicationCategory>();
        }

        return await context.ApplicationCategories.AsNoTracking()
            .OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<ApplicationCategory?> GetByIdAsync(int id, ClaimsPrincipal user)
    {
        if (!IsAdmin(user)) return null;

        return await context.ApplicationCategories.AsNoTracking()
            .Include(c => c.Applications).FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<CategoryOperationResult> CreateAsync(string name, ClaimsPrincipal user)
    {
        if (!IsAdmin(user)) return new() { Status = CategoryOperationStatus.Forbidden };

        var entity = new ApplicationCategory { Name = name?.Trim() ?? string.Empty };
        var errors = Validate(entity);
        if (errors.Count > 0)
            return new() { Status = CategoryOperationStatus.Invalid, Errors = errors };

        context.ApplicationCategories.Add(entity);
        await context.SaveChangesAsync();
        return new() { Status = CategoryOperationStatus.Success };
    }

    public async Task<CategoryOperationResult> UpdateAsync(int id, string name, ClaimsPrincipal user)
    {
        if (!IsAdmin(user)) return new() { Status = CategoryOperationStatus.Forbidden };

        var entity = await context.ApplicationCategories.FindAsync(id);
        if (entity == null) return new() { Status = CategoryOperationStatus.NotFound };

        var candidate = new ApplicationCategory { Name = name?.Trim() ?? string.Empty };
        var errors = Validate(candidate);
        if (errors.Count > 0)
            return new() { Status = CategoryOperationStatus.Invalid, Errors = errors };

        entity.Name = candidate.Name;
        await context.SaveChangesAsync();
        return new() { Status = CategoryOperationStatus.Success };
    }

    public async Task<CategoryOperationResult> DeleteAsync(int id, ClaimsPrincipal user)
    {
        if (!IsAdmin(user)) return new() { Status = CategoryOperationStatus.Forbidden };

        var entity = await context.ApplicationCategories.FindAsync(id);
        if (entity == null) return new() { Status = CategoryOperationStatus.NotFound };

        if (await context.Applications.AnyAsync(a => a.CategoryId == id))
        {
            return new()
            {
                Status = CategoryOperationStatus.Invalid,
                Errors = new() { [string.Empty] = "Cannot delete a category used by applications." }
            };
        }

        context.ApplicationCategories.Remove(entity);
        await context.SaveChangesAsync();
        return new() { Status = CategoryOperationStatus.Success };
    }

    private static bool IsAdmin(ClaimsPrincipal user)
    {
        return user.Identity?.IsAuthenticated == true && user.IsInRole(RoleNames.Administrator);
    }

    private static Dictionary<string, string> Validate(ApplicationCategory category)
    {
        var errors = new Dictionary<string, string>();
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(category, new ValidationContext(category), results, true);
        foreach (var result in results)
            foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                errors.TryAdd(member, result.ErrorMessage ?? "Enter a valid value.");
        return errors;
    }
}
