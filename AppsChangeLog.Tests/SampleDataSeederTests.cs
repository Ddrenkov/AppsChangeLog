using AppsChangeLog.Data;
using AppsChangeLog.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;

namespace AppsChangeLog.Tests;

public class SampleDataSeederTests : ServiceTestBase
{
    [Theory]
    [InlineData("Development", "true", true)]
    [InlineData("Development", "false", false)]
    [InlineData("Production", "true", false)]
    [InlineData("Testing", "true", false)]
    [InlineData("Staging", "true", false)]
    public void Sample_data_requires_development_and_explicit_setting(string environment, string enabled, bool expected)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["SeedSampleData"] = enabled }).Build();
        Assert.Equal(expected, SampleDataSeeder.IsEnabled(
            new HostingEnvironment { EnvironmentName = environment }, config));
    }

    [Fact]
    public void Missing_setting_does_not_enable_sample_data()
    {
        Assert.False(SampleDataSeeder.IsEnabled(
            new HostingEnvironment { EnvironmentName = "Development" }, new ConfigurationBuilder().Build()));
    }

    [Fact]
    public async Task Empty_database_gets_two_separate_vendors_and_complete_release_history()
    {
        await Context.Database.EnsureDeletedAsync();
        Context.ChangeTracker.Clear();
        await Context.Database.EnsureCreatedAsync();
        await Seed();
        Assert.Equal(2, await Context.Vendors.CountAsync());
        Assert.Equal(2, await Context.ApplicationCategories.CountAsync());
        Assert.Equal(2, await Context.Applications.CountAsync());
        Assert.Equal(4, await Context.ApplicationReleases.CountAsync());
        Assert.Equal(4, await Context.ReleaseChanges.CountAsync());
        foreach (var email in new[] { "office.demo@example.com", "banking.demo@example.com" })
        {
            var user = (await UserManager.FindByEmailAsync(email))!;
            Assert.True(await UserManager.CheckPasswordAsync(user, "Demo!123"));
            Assert.Equal(RoleNames.User, Assert.Single(await UserManager.GetRolesAsync(user)));
            var visible = await Applications.GetVisibleAsync(Principal(user.Id, RoleNames.User));
            var app = Assert.Single(visible!);
            Assert.Equal(user.VendorID, app.VendorId);
            Assert.Equal("1.1.0", Assert.Single(app.Releases).VersionNumber);
        }
    }

    [Fact]
    public async Task Repeated_seed_does_not_duplicate_records_or_overwrite_edits_and_passwords()
    {
        await Seed();
        var user = (await UserManager.FindByEmailAsync("office.demo@example.com"))!;
        Assert.True((await UserManager.ChangePasswordAsync(user, "Demo!123", "Changed!456")).Succeeded);
        var release = await Context.ApplicationReleases.FirstAsync(r => r.Application.Name == "Demo Employee Manager");
        release.ImportInstructions = "Keep my edited steps";
        await Context.SaveChangesAsync();

        await Seed();
        Assert.Equal(4, await Context.Vendors.CountAsync());
        Assert.Equal(2, await Context.ApplicationCategories.CountAsync());
        Assert.Equal(4, await Context.Applications.CountAsync());
        Assert.Equal(6, await Context.ApplicationReleases.CountAsync());
        Assert.Equal(4, await Context.ReleaseChanges.CountAsync());
        Assert.Equal(5, await Context.Users.CountAsync());
        Assert.True(await UserManager.CheckPasswordAsync(user, "Changed!456"));
        Assert.Equal("Keep my edited steps", (await Context.ApplicationReleases.FindAsync(release.Id))!.ImportInstructions);
        Assert.Equal("Payroll", (await Context.Applications.FindAsync(11))!.Name);
    }

    [Fact]
    public async Task Existing_account_with_demo_email_is_not_reassigned_or_granted_roles()
    {
        var existing = (await UserManager.FindByIdAsync("vendor-a"))!;
        existing.Email = "office.demo@example.com";
        Assert.True((await UserManager.UpdateAsync(existing)).Succeeded);
        await Seed();
        Assert.Equal(1, existing.VendorID);
        Assert.Equal("vendor-a", existing.UserName);
        Assert.Empty(await UserManager.GetRolesAsync(existing));
        Assert.Single(await Context.Users.Where(u => u.Email == existing.Email).ToListAsync());
    }

    private async Task Seed()
    {
        await IdentitySeeder.SeedRolesAsync(RoleManager, UserManager);
        await SampleDataSeeder.SeedAsync(Context, UserManager);
    }
}
