using AppsChangeLog.Security;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Tests;

public class ReleasePageTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/Applications/Details/11")]
    [InlineData("/Applications/Edit/11")]
    [InlineData("/Releases/Details/101")]
    [InlineData("/Releases/Create/11")]
    [InlineData("/Releases/Edit/101")]
    [InlineData("/ReleaseChanges/Create/101")]
    [InlineData("/ReleaseChanges/Edit/501")]
    [InlineData("/ReleaseChanges/Delete/501")]
    public async Task Owner_can_load_release_pages(string path)
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_shows_release_version_instead_of_legacy_value()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var html = await client.GetStringAsync("/");
        Assert.Contains("1.0.0", html);
        Assert.DoesNotContain("legacy-version", html);
    }

    [Fact]
    public async Task Change_text_is_html_encoded_by_razor()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var html = await client.GetStringAsync("/Releases/Details/101");
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>alert", html);
    }

    [Fact]
    public async Task Release_post_without_antiforgery_token_is_rejected()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var response = await client.PostAsync("/Releases/Create/11", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["VersionNumber"] = "2.0.0", ["ReleaseDate"] = "2026-12-01", ["ImportInstructions"] = "Run import"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Actual_form_binding_ignores_posted_ids_and_supports_create_edit_and_delete()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var create = await Post(client, "/Releases/Create/11", new()
        {
            ["Id"] = "202", ["ApplicationId"] = "22", ["VersionNumber"] = "2.0.0",
            ["ReleaseDate"] = "2026-12-01", ["ImportInstructions"] = "Run import"
        });
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        var location = create.Headers.Location!.ToString();
        var releaseId = int.Parse(location.Split('/').Last());

        var duplicate = await Post(client, "/Releases/Create/11", new()
        {
            ["VersionNumber"] = "2.0.0", ["ReleaseDate"] = "2026-12-01", ["ImportInstructions"] = "Run import"
        });
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Contains("already has a release", await duplicate.Content.ReadAsStringAsync());

        var edited = await Post(client, $"/Releases/Edit/{releaseId}", new()
        {
            ["Id"] = "202", ["ApplicationId"] = "22", ["VersionNumber"] = "2.1.0",
            ["ReleaseDate"] = "2026-12-01", ["ImportInstructions"] = "Updated import"
        });
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);

        var change = await Post(client, $"/ReleaseChanges/Create/{releaseId}", new()
        {
            ["Id"] = "501", ["ReleaseId"] = "202", ["Title"] = "Search fix",
            ["Description"] = "Fixed results", ["Type"] = "2"
        });
        Assert.Equal(HttpStatusCode.Redirect, change.StatusCode);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var saved = await context.ApplicationReleases.AsNoTracking().SingleAsync(r => r.Id == releaseId);
        Assert.Equal(11, saved.ApplicationId);
        Assert.Equal("2.1.0", saved.VersionNumber);
        var savedChange = await context.ReleaseChanges.AsNoTracking().SingleAsync(c => c.ReleaseId == releaseId);
        Assert.NotEqual(501, savedChange.Id);

        var delete = await Post(client, $"/ReleaseChanges/Delete/{savedChange.Id}", new());
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        Assert.False(await context.ReleaseChanges.AsNoTracking().AnyAsync(c => c.Id == savedChange.Id));
    }

    [Fact]
    public async Task Vendor_cannot_access_another_vendor_through_http_routes()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        foreach (var path in new[] { "/Releases/Details/202", "/Releases/Edit/202", "/Releases/Create/22" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);

        var ownForm = await client.GetStringAsync("/Releases/Create/11");
        var token = Regex.Match(ownForm, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success);
        var response = await client.PostAsync("/Releases/Create/22", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value),
            ["VersionNumber"] = "2.0.0", ["ReleaseDate"] = "2026-12-01", ["ImportInstructions"] = "Run import"
        }));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpClient Client(ReleaseTestApplication factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Test-User", "vendor-a");
        return client;
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path, Dictionary<string, string> fields)
    {
        var html = await client.GetStringAsync(path);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "The form must include an anti-forgery token.");
        fields["__RequestVerificationToken"] = WebUtility.HtmlDecode(match.Groups[1].Value);
        return await client.PostAsync(path, new FormUrlEncodedContent(fields));
    }
}

internal sealed class ReleaseTestApplication : WebApplicationFactory<Program>
{
    private readonly string databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Test-only keys: keep anti-forgery protection without writing to the user's profile.
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
                options.DefaultForbidScheme = "Test";
            }).AddScheme<AuthenticationSchemeOptions, ReleaseTestAuthentication>("Test", _ => { });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureCreated();
        context.Vendors.AddRange(new Vendor { Id = 1, Name = "Alpha" }, new Vendor { Id = 2, Name = "Beta" });
        context.Users.AddRange(
            new User { Id = "vendor-a", UserName = "alice", Email = "alice@example.com", FullName = "Alice", VendorID = 1 },
            new User { Id = "admin", UserName = "test-admin", Email = "admin@example.com", FullName = "Test Administrator" },
            new User { Id = "unassigned", UserName = "unassigned", Email = "unassigned@example.com", FullName = "Unassigned" });
        context.Applications.AddRange(App(11, 1), App(22, 2));
        context.ApplicationReleases.AddRange(
            new ApplicationRelease { Id = 101, ApplicationId = 11, VersionNumber = "1.0.0", ReleaseDate = new DateTime(2026, 12, 1), ImportInstructions = "Run import" },
            new ApplicationRelease { Id = 202, ApplicationId = 22, VersionNumber = "1.0.0", ReleaseDate = new DateTime(2026, 12, 1), ImportInstructions = "Run import" });
        context.ReleaseChanges.Add(new ReleaseChange
        {
            Id = 501, ReleaseId = 101, Title = "Search fix", Description = "<script>alert('test')</script>"
        });
        context.SaveChanges();
        return host;
    }

    private static AppEntity App(int id, int vendorId) => new()
    {
        Id = id, VendorId = vendorId, Name = "App " + id, CurrVersion = "legacy-version",
        WhatWasChanged = "Old changes", InstructionsForImport = "Old import",
        ReleaseDate = new DateTime(2026, 11, 1)
    };
}

internal sealed class ReleaseTestAuthentication : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public ReleaseTestAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder) : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var userId))
            return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, userId.ToString()),
            new Claim(ClaimTypes.Role, userId.ToString() == "admin" ? RoleNames.Administrator : RoleNames.User)
        }, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
