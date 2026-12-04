using System.Net;
using System.Text.RegularExpressions;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppsChangeLog.Tests;

public class DeletionRequestTests
{
    [Fact]
    public async Task Vendor_with_applications_or_users_cannot_be_deleted_through_form()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var response = await Delete(client, "/Administration/Vendors/Delete/1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Cannot delete a vendor", await response.Content.ReadAsStringAsync());
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await context.Vendors.AnyAsync(v => v.Id == 1));
        Assert.True(await context.Applications.AnyAsync(a => a.Id == 11));
        Assert.True(await context.Users.AnyAsync(u => u.VendorID == 1));
    }

    [Fact]
    public async Task Used_category_cannot_be_deleted_through_form()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var category = new ApplicationCategory { Name = "HR" };
            context.ApplicationCategories.Add(category);
            await context.SaveChangesAsync();
            (await context.Applications.FindAsync(11))!.CategoryId = category.Id;
            await context.SaveChangesAsync();
            var response = await Delete(client, "/Administration/Categories/Delete/" + category.Id);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(await context.ApplicationCategories.AsNoTracking().AnyAsync(c => c.Id == category.Id));
            Assert.Contains("cannot delete", (await response.Content.ReadAsStringAsync()).ToLowerInvariant());
        }
    }

    [Fact]
    public async Task Deleting_application_preserves_other_vendor_and_vendor_records()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var response = await Delete(client, "/Applications/Delete/11");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await context.Applications.AnyAsync(a => a.Id == 11));
        Assert.True(await context.Applications.AnyAsync(a => a.Id == 22));
        Assert.True(await context.ApplicationReleases.AnyAsync(r => r.Id == 202));
        Assert.Equal(2, await context.Vendors.CountAsync());
    }

    [Fact]
    public void Model_configures_cascade_for_history_and_restrict_for_vendors()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // InMemory does not run SQL cascade deletes for unloaded children.
        // Check the configured rules here; SQL execution needs a relational database test.
        var release = context.Model.FindEntityType(typeof(ApplicationRelease))!;
        Assert.Equal(DeleteBehavior.Cascade, Assert.Single(release.GetForeignKeys()).DeleteBehavior);
        var change = context.Model.FindEntityType(typeof(ReleaseChange))!;
        Assert.Equal(DeleteBehavior.Cascade, Assert.Single(change.GetForeignKeys()).DeleteBehavior);
        var application = context.Model.FindEntityType(typeof(AppsChangeLog.Models.Application))!;
        Assert.All(application.GetForeignKeys(), fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
    }

    private static HttpClient Client(ReleaseTestApplication factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Test-User", "admin");
        return client;
    }

    private static async Task<HttpResponseMessage> Delete(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success);
        return await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
        }));
    }
}
