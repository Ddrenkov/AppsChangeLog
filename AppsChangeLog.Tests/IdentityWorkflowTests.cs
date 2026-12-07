using System.Net;
using System.Text.RegularExpressions;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AppsChangeLog.Tests;

public class IdentityWorkflowTests
{
    [Fact]
    public async Task Administrator_and_two_vendors_complete_workflow_with_real_cookies()
    {
        using var factory = new IdentityWorkflowApplication();
        using var admin = Client(factory);
        using var owner = Client(factory);
        using var other = Client(factory);
        AssertLoginRedirect(await owner.GetAsync("/"));
        await Login(admin, "root", "root");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, "/Administration/Vendors/Create",
            new() { ["Name"] = "Workflow vendor", ["ContactEmail"] = "workflow@example.com" })).StatusCode);
        int vendorId;
        using (var scope = factory.Services.CreateScope())
            vendorId = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Vendors
                .Where(v => v.Name == "Workflow vendor").Select(v => v.Id).SingleAsync();

        var userFields = UserFields(vendorId);
        Assert.Equal(HttpStatusCode.Redirect,
            (await Post(admin, "/Administration/Users/Create", userFields)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, "/Applications/Create", new()
        {
            ["Name"] = "Workflow application", ["VendorId"] = vendorId.ToString(),
            ["CurrVersion"] = "1.0.0", ["ReleaseDate"] = "2026-12-07",
            ["WhatWasChanged"] = "First release", ["InstructionsForImport"] = "Run initial import"
        })).StatusCode);
        int appId;
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            appId = await context.Applications.Where(a => a.Name == "Workflow application").Select(a => a.Id).SingleAsync();
            Assert.Single(await context.ApplicationReleases.Where(r => r.ApplicationId == appId).ToListAsync());
        }

        await Login(owner, "workflow@example.com", "Workflow!123");
        await Login(other, "banking.demo@example.com", "Demo!123");
        var dashboard = await owner.GetStringAsync("/");
        Assert.Contains("Workflow application", dashboard);
        Assert.DoesNotContain("Demo ATM Monitor", dashboard);
        Assert.DoesNotContain("Demo Employee Manager", dashboard);
        var created = await Post(owner, "/Releases/Create/" + appId, new()
        {
            ["VersionNumber"] = "2.0.0", ["ReleaseDate"] = "2026-12-07", ["ImportInstructions"] = "Run second import"
        });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var releasePath = created.Headers.Location!.ToString();
        int releaseId = int.Parse(releasePath.Split('/').Last());
        Assert.Equal(HttpStatusCode.Redirect, (await Post(owner, "/ReleaseChanges/Create/" + releaseId, new()
        {
            ["Title"] = "New search", ["Description"] = "<script>alert('example')</script>", ["Type"] = "1"
        })).StatusCode);
        var details = await owner.GetStringAsync(releasePath);
        Assert.Contains("&lt;script&gt;", details);
        Assert.DoesNotContain("<script>alert", details);
        Assert.Contains("2.0.0", await owner.GetStringAsync("/"));

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/Applications/Details/" + appId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/Releases/Edit/" + releaseId)).StatusCode);
        var forged = await Post(other, "/Releases/Edit/" + releaseId, new()
        {
            ["VersionNumber"] = "Hacked", ["ReleaseDate"] = "2026-12-07", ["ImportInstructions"] = "Wrong vendor"
        }, "/");
        Assert.Equal(HttpStatusCode.NotFound, forged.StatusCode);
        var blockedDelete = await Post(owner, "/Applications/Delete/" + appId, new(), "/");
        Assert.Equal(HttpStatusCode.Redirect, blockedDelete.StatusCode);
        Assert.Contains("/Account/AccessDenied", blockedDelete.Headers.Location!.ToString());
        var blockedVendor = await Post(admin, "/Administration/Vendors/Delete/" + vendorId, new());
        Assert.Equal(HttpStatusCode.OK, blockedVendor.StatusCode);
        Assert.Contains("Cannot delete a vendor", await blockedVendor.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Redirect, (await Post(owner, "/Account/Logout", new(), "/")).StatusCode);
        AssertLoginRedirect(await owner.GetAsync("/"));
        using var verification = factory.Services.CreateScope();
        var db = verification.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Applications.AnyAsync(a => a.Id == appId));
        Assert.Equal("2.0.0", (await db.ApplicationReleases.FindAsync(releaseId))!.VersionNumber);
    }

    [Theory]
    [InlineData("https://example.com", "/")]
    [InlineData("//example.com", "/")]
    [InlineData("/Applications", "/Applications")]
    public async Task Login_accepts_local_return_urls_only(string returnUrl, string expected)
    {
        using var factory = new IdentityWorkflowApplication();
        using var client = Client(factory);
        var response = await Post(client, "/Account/Login", new()
        {
            ["email"] = "root", ["password"] = "root", ["returnUrl"] = returnUrl
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Failed_user_form_keeps_safe_fields_without_returning_passwords()
    {
        using var factory = new IdentityWorkflowApplication();
        using var client = Client(factory);
        await Login(client, "root", "root");
        var fields = UserFields(1);
        fields["FullName"] = "Alice <example>";
        fields["ConfirmPassword"] = "Different!456";
        var response = await Post(client, "/Administration/Users/Create", fields);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Alice &lt;example&gt;", html);
        Assert.Contains("workflow@example.com", html);
        Assert.Contains("The passwords do not match.", html);
        Assert.DoesNotContain("Workflow!123", html);
        Assert.DoesNotContain("Different!456", html);
        using var scope = factory.Services.CreateScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<User>>().FindByEmailAsync("workflow@example.com"));
    }

    [Fact]
    public async Task Bad_login_and_missing_token_do_not_create_authenticated_session()
    {
        using var factory = new IdentityWorkflowApplication();
        using var client = Client(factory);
        var bad = await Post(client, "/Account/Login", new() { ["email"] = "root", ["password"] = "Wrong!123" });
        Assert.Contains("Invalid login attempt.", await bad.Content.ReadAsStringAsync());
        AssertLoginRedirect(await client.GetAsync("/"));
        var missingToken = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["email"] = "root", ["password"] = "root"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        AssertLoginRedirect(await client.GetAsync("/"));
    }

    [Fact]
    public async Task Administrator_account_cannot_be_deleted_through_direct_post()
    {
        using var factory = new IdentityWorkflowApplication();
        using var client = Client(factory);
        await Login(client, "root", "root");
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var root = (await users.FindByNameAsync("root"))!;
        var response = await Post(client, "/Administration/Users/Delete/" + root.Id, new(), "/");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        Assert.NotNull(await users.FindByIdAsync(root.Id));
    }

    private static Dictionary<string, string> UserFields(int vendorId) => new()
    {
        ["FullName"] = "Workflow User", ["Email"] = "workflow@example.com",
        ["VendorId"] = vendorId.ToString(), ["Password"] = "Workflow!123", ["ConfirmPassword"] = "Workflow!123"
    };

    private static HttpClient Client(IdentityWorkflowApplication factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static void AssertLoginRedirect(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    private static async Task Login(HttpClient client, string email, string password)
    {
        var response = await Post(client, "/Account/Login", new() { ["email"] = email, ["password"] = password });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path,
        Dictionary<string, string> fields, string? tokenPage = null)
    {
        var html = await client.GetStringAsync(tokenPage ?? path);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success);
        fields["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value);
        return await client.PostAsync(path, new FormUrlEncodedContent(fields));
    }
}

internal sealed class IdentityWorkflowApplication : WebApplicationFactory<Program>
{
    private readonly string databaseName = Guid.NewGuid().ToString();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName)
                // Transactions are exercised only as control flow here, not as SQL rollback guarantees.
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureCreated();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        IdentitySeeder.SeedRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(), users).GetAwaiter().GetResult();
        IdentitySeeder.SeedDevelopmentAdministratorAsync(users).GetAwaiter().GetResult();
        SampleDataSeeder.SeedAsync(context, users).GetAwaiter().GetResult();
        return host;
    }
}
