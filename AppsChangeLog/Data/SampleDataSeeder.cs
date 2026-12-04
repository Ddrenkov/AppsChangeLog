using AppsChangeLog.Models;
using AppsChangeLog.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Data;

public static class SampleDataSeeder
{
    public static bool IsEnabled(IHostEnvironment environment, IConfiguration configuration) =>
        environment.IsDevelopment() && configuration.GetValue<bool>("SeedSampleData");

    public static async Task SeedAsync(ApplicationDbContext context, UserManager<User> userManager)
    {
        var hr = await Category(context, "Human resources");
        var banking = await Category(context, "Banking");
        var office = await Vendor(context, "Demo Office Software", "office@example.com");
        var bank = await Vendor(context, "Demo Banking Software", "banking@example.com");
        await context.SaveChangesAsync();

        await Application(context, "Demo Employee Manager", office.Id, hr.Id,
            "Manage employee records and leave requests.", "Fixed the leave balance calculation.");
        await Application(context, "Demo ATM Monitor", bank.Id, banking.Id,
            "Show the status of company ATMs.", "Added a warning when an ATM is offline.");
        await context.SaveChangesAsync();

        await Account(userManager, "office.demo@example.com", "Office Demo User", office.Id);
        await Account(userManager, "banking.demo@example.com", "Banking Demo User", bank.Id);
    }

    private static async Task<ApplicationCategory> Category(ApplicationDbContext context, string name)
    {
        var category = await context.ApplicationCategories.SingleOrDefaultAsync(c => c.Name == name);
        if (category != null) return category;
        category = new ApplicationCategory { Name = name };
        context.ApplicationCategories.Add(category);
        return category;
    }

    private static async Task<Vendor> Vendor(ApplicationDbContext context, string name, string email)
    {
        var vendor = await context.Vendors.SingleOrDefaultAsync(v => v.Name == name);
        if (vendor != null) return vendor;
        vendor = new Vendor { Name = name, ContactEmail = email };
        context.Vendors.Add(vendor);
        return vendor;
    }

    private static async Task Application(ApplicationDbContext context, string name, int vendorId,
        int categoryId, string firstChange, string latestChange)
    {
        // Leave existing applications and their edited releases as they are.
        if (await context.Applications.AnyAsync(a => a.Name == name && a.VendorId == vendorId)) return;
        var application = new AppEntity
        {
            Name = name, VendorId = vendorId, CategoryId = categoryId,
            CurrVersion = "1.1.0", ReleaseDate = new DateTime(2026, 12, 4),
            WhatWasChanged = latestChange,
            InstructionsForImport = "Back up the database, install the update, and check the application."
        };
        application.Releases.Add(Release("1.0.0", new DateTime(2026, 11, 28), firstChange, ChangeType.NewFeature));
        application.Releases.Add(Release("1.1.0", application.ReleaseDate, latestChange, ChangeType.Improvement));
        context.Applications.Add(application);
    }

    private static ApplicationRelease Release(string version, DateTime date, string description, ChangeType type) => new()
    {
        VersionNumber = version, ReleaseDate = date,
        ImportInstructions = "Back up the database, install the update, and check the application.",
        Changes = new List<ReleaseChange>
        {
            new() { Title = "Changes in " + version, Description = description, Type = type }
        }
    };

    private static async Task Account(UserManager<User> userManager, string email, string name, int vendorId)
    {
        // Do not change the password, vendor, or roles of an existing account.
        if (await userManager.FindByNameAsync(email) != null || await userManager.FindByEmailAsync(email) != null)
            return;
        var user = new User { UserName = email, Email = email, FullName = name, VendorID = vendorId };
        Check(await userManager.CreateAsync(user, "Demo!123"));
        Check(await userManager.AddToRoleAsync(user, RoleNames.User));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
