using System.Security.Claims;
using AppsChangeLog.Models;
using AppsChangeLog.Security;
using Microsoft.AspNetCore.Identity;

namespace AppsChangeLog.Data;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager, UserManager<User> userManager)
    {
        foreach (var name in new[] { RoleNames.Administrator, RoleNames.User })
        {
            if (!await roleManager.RoleExistsAsync(name))
                Check(await roleManager.CreateAsync(new IdentityRole(name)));
        }

        await TransferRoleAsync("Admin", RoleNames.Administrator, roleManager, userManager);
        await TransferRoleAsync("Vendor", RoleNames.User, roleManager, userManager);
    }

    private static async Task TransferRoleAsync(string oldName, string newName,
        RoleManager<IdentityRole> roleManager, UserManager<User> userManager)
    {
        var oldRole = await roleManager.FindByNameAsync(oldName);
        if (oldRole == null) return;

        var newRole = (await roleManager.FindByNameAsync(newName))!;
        var existingClaims = (await roleManager.GetClaimsAsync(newRole)).ToList();
        foreach (var claim in await roleManager.GetClaimsAsync(oldRole))
        {
            if (!existingClaims.Any(c => c.Type == claim.Type && c.Value == claim.Value))
            {
                Check(await roleManager.AddClaimAsync(newRole, new Claim(claim.Type, claim.Value)));
                existingClaims.Add(claim);
            }
        }

        foreach (var user in await userManager.GetUsersInRoleAsync(oldName))
        {
            // Add the new role before removing the old assignment.
            if (!await userManager.IsInRoleAsync(user, newName))
                Check(await userManager.AddToRoleAsync(user, newName));
            Check(await userManager.RemoveFromRoleAsync(user, oldName));
            Check(await userManager.UpdateSecurityStampAsync(user));
        }

        Check(await roleManager.DeleteAsync(oldRole));
    }

    public static async Task SeedDevelopmentAdministratorAsync(UserManager<User> userManager)
    {
        var root = await userManager.FindByNameAsync("root");
        if (root == null)
        {
            root = new User
            {
                UserName = "root", Email = "root@example.com",
                FullName = "Root Administrator", EmailConfirmed = true
            };
            // This short password is only for the existing local development account.
            root.PasswordHash = userManager.PasswordHasher.HashPassword(root, "root");
            Check(await userManager.CreateAsync(root));
        }

        if (!await userManager.IsInRoleAsync(root, RoleNames.Administrator))
            Check(await userManager.AddToRoleAsync(root, RoleNames.Administrator));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
