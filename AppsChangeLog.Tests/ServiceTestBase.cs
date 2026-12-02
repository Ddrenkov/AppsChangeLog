using Microsoft.AspNetCore.Identity;
using AppsChangeLog.Security;
using System.Security.Claims;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Tests;

public abstract class ServiceTestBase : IDisposable
{
    private readonly ServiceProvider provider;
    private readonly IServiceScope scope;

    protected ApplicationDbContext Context { get; }
    protected IApplicationService Applications { get; }
    protected IVendorService Vendors { get; }
    protected IReleaseService Releases { get; }
    protected ICategoryService Categories { get; }
    protected IReleaseChangeService Changes { get; }
    protected RoleManager<IdentityRole> RoleManager { get; }
    protected UserManager<User> UserManager { get; }

    protected static ClaimsPrincipal Admin => Principal("admin", RoleNames.Administrator);
    protected static ClaimsPrincipal VendorA => Principal("vendor-a", RoleNames.User);
    protected static ClaimsPrincipal VendorB => Principal("vendor-b", RoleNames.User);
    protected static ClaimsPrincipal UnassignedVendor => Principal("unassigned", RoleNames.User);
    protected static ClaimsPrincipal Anonymous => new(new ClaimsIdentity());

    protected ServiceTestBase()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<User>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IVendorService, VendorService>();
        services.AddScoped<IReleaseService, ReleaseService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IReleaseChangeService, ReleaseChangeService>();

        provider = services.BuildServiceProvider(validateScopes: true);
        scope = provider.CreateScope();
        Context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Applications = scope.ServiceProvider.GetRequiredService<IApplicationService>();
        Vendors = scope.ServiceProvider.GetRequiredService<IVendorService>();
        Releases = scope.ServiceProvider.GetRequiredService<IReleaseService>();
        Categories = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        Changes = scope.ServiceProvider.GetRequiredService<IReleaseChangeService>();
        RoleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        UserManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        Context.Vendors.AddRange(
            new Vendor { Id = 1, Name = "Alpha" },
            new Vendor { Id = 2, Name = "Beta" });
        Context.Users.AddRange(
            new User { Id = "vendor-a", UserName = "vendor-a", FullName = "Alice", VendorID = 1 },
            new User { Id = "vendor-b", UserName = "vendor-b", FullName = "Bob", VendorID = 2 },
            new User { Id = "unassigned", UserName = "unassigned", FullName = "No vendor" });

        var first = ValidApplication(1);
        first.Id = 11;
        first.Name = "Payroll";
        var second = ValidApplication(2);
        second.Id = 22;
        second.Name = "ATM";
        Context.Applications.AddRange(first, second);

        var releaseA = ValidRelease();
        releaseA.Id = 101;
        releaseA.ApplicationId = 11;
        var releaseB = ValidRelease();
        releaseB.Id = 202;
        releaseB.ApplicationId = 22;
        Context.ApplicationReleases.AddRange(releaseA, releaseB);
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
    }

    protected static ClaimsPrincipal Principal(string id, string role)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id),
                new Claim(ClaimTypes.Role, role)
            }, "Test"));
    }

    protected static AppEntity ValidApplication(int vendorId = 1)
    {
        return new AppEntity
        {
            Name = "New application",
            WhatWasChanged = "Added employee search",
            CurrVersion = "1.0.0",
            InstructionsForImport = "Run the import tool",
            ReleaseDate = new DateTime(2026, 11, 28),
            VendorId = vendorId
        };
    }

    protected static ApplicationRelease ValidRelease(string version = "1.0.0")
    {
        return new ApplicationRelease
        {
            VersionNumber = version,
            ReleaseDate = new DateTime(2026, 11, 28),
            ImportInstructions = "Run the import tool"
        };
    }

    public void Dispose()
    {
        scope.Dispose();
        provider.Dispose();
    }
}
