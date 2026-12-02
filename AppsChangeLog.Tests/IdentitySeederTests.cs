using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class IdentitySeederTests : ServiceTestBase
{
    [Fact]
    public async Task Legacy_roles_are_transferred_without_changing_password_or_vendor()
    {
        Assert.True((await RoleManager.CreateAsync(new IdentityRole("Admin"))).Succeeded);
        Assert.True((await RoleManager.CreateAsync(new IdentityRole("Vendor"))).Succeeded);
        var administrator = (await UserManager.FindByIdAsync("vendor-b"))!;
        var vendor = (await UserManager.FindByIdAsync("vendor-a"))!;
        vendor.PasswordHash = UserManager.PasswordHasher.HashPassword(vendor, "Existing!123");
        Assert.True((await UserManager.UpdateAsync(vendor)).Succeeded);
        Assert.True((await UserManager.AddToRoleAsync(administrator, "Admin")).Succeeded);
        Assert.True((await UserManager.AddToRoleAsync(vendor, "Vendor")).Succeeded);
        var oldPasswordHash = vendor.PasswordHash;
        var oldStamp = vendor.SecurityStamp;

        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);

        Assert.True(await UserManager.IsInRoleAsync(administrator, RoleNames.Administrator));
        Assert.True(await UserManager.IsInRoleAsync(vendor, RoleNames.User));
        Assert.Equal(1, vendor.VendorID);
        Assert.Equal(oldPasswordHash, vendor.PasswordHash);
        Assert.True(await UserManager.CheckPasswordAsync(vendor, "Existing!123"));
        Assert.NotEqual(oldStamp, vendor.SecurityStamp);
        Assert.False(await RoleManager.RoleExistsAsync("Admin"));
        Assert.False(await RoleManager.RoleExistsAsync("Vendor"));
    }

    [Fact]
    public async Task Existing_target_role_and_claims_are_merged_without_duplicates()
    {
        var oldRole = new IdentityRole("Admin");
        var newRole = new IdentityRole(RoleNames.Administrator);
        Assert.True((await RoleManager.CreateAsync(oldRole)).Succeeded);
        Assert.True((await RoleManager.CreateAsync(newRole)).Succeeded);
        var claim = new Claim("permission", "manage-applications");
        Assert.True((await RoleManager.AddClaimAsync(oldRole, claim)).Succeeded);
        Assert.True((await RoleManager.AddClaimAsync(newRole, claim)).Succeeded);
        var user = (await UserManager.FindByIdAsync("vendor-a"))!;
        Assert.True((await UserManager.AddToRoleAsync(user, "Admin")).Succeeded);
        Assert.True((await UserManager.AddToRoleAsync(user, RoleNames.Administrator)).Succeeded);

        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);
        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);

        Assert.Equal(RoleNames.Administrator, Assert.Single(await UserManager.GetRolesAsync(user)));
        Assert.Single(await RoleManager.GetClaimsAsync(newRole));
        Assert.Equal(2, await Context.Roles.CountAsync());
        Assert.Single(await Context.UserRoles.ToListAsync());
    }

    [Fact]
    public async Task Repeated_role_setup_keeps_security_stamp_and_does_not_create_root()
    {
        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);
        var user = (await UserManager.FindByIdAsync("vendor-a"))!;
        var stamp = user.SecurityStamp;
        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);
        Assert.Equal(stamp, user.SecurityStamp);
        Assert.Null(await UserManager.FindByNameAsync("root"));
        Assert.Equal(2, await Context.Roles.CountAsync());
    }

    [Fact]
    public async Task Development_root_setup_does_not_reset_an_existing_password()
    {
        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);
        await IdentitySeeder.SeedDevelopmentAdministratorAsync(UserManager);
        var root = (await UserManager.FindByNameAsync("root"))!;
        Assert.True(await UserManager.CheckPasswordAsync(root, "root"));
        Assert.True((await UserManager.ChangePasswordAsync(root, "root", "Changed!123")).Succeeded);

        await IdentitySeeder.SeedDevelopmentAdministratorAsync(UserManager);
        Assert.True(await UserManager.CheckPasswordAsync(root, "Changed!123"));
        Assert.True(await UserManager.IsInRoleAsync(root, RoleNames.Administrator));
    }

    [Fact]
    public async Task User_role_without_vendor_does_not_gain_application_access()
    {
        Assert.True((await RoleManager.CreateAsync(new IdentityRole("Vendor"))).Succeeded);
        var user = (await UserManager.FindByIdAsync("unassigned"))!;
        Assert.True((await UserManager.AddToRoleAsync(user, "Vendor")).Succeeded);
        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);
        Assert.True(await UserManager.IsInRoleAsync(user, RoleNames.User));
        Assert.Null(await Applications.GetVisibleAsync(UnassignedVendor));
    }

    [Fact]
    public async Task Legacy_role_claims_are_no_longer_accepted_as_authorization()
    {
        Assert.Null(await Applications.GetVisibleAsync(Principal("vendor-a", "Admin")));
        Assert.Null(await Applications.GetVisibleAsync(Principal("vendor-a", "Vendor")));
    }
}
